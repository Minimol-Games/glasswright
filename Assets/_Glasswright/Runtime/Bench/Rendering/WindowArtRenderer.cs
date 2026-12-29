using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Geometry;
using Glasswright.Core.Bench.Rendering;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Glasswright.Bench.Rendering
{
    /// <summary>
    /// D13 · desenha a arte do vitral inteiro numa RenderTexture, como o HTML pinta o canvas (bancada Le/j1): fundo da
    /// silhueta, o vidro de cada região (Ei), a grisalha, o chumbo em 3 traços com nós de solda, a faixa de reflexo,
    /// a moldura e, com a mesa de luz apagada, o véu. As peças recortam esta arte.
    /// A textura guarda os bytes de cor do HTML sem conversão de gama (formato UNorm linear); quem a mostra converte
    /// (shader WindowArtDisplay). Os detalhes especiais do V01/V10 (Ve) e o motivo escondido (Se) vêm do Core como
    /// chamadas de canvas (<see cref="WindowDetails"/>, <see cref="HiddenMotifs"/>), viram malhas no
    /// <see cref="ArtPathCanvas"/> e são pintados aqui na mesma ordem do HTML.
    /// </summary>
    public sealed partial class WindowArtRenderer : IDisposable
    {
        // HTML: constantes da bancada.
        private const string LeadDark = "#26242C"; // O6
        private const string LeadCore = "#4B4954";
        private const string KnotColor = "#3E3C46";
        private const string StripBody = "#3A3842"; // Pn
        private const string InkBrown = "#3A2A20"; // Te
        private const double MaxArtSide = 2700; // P8

        /// <summary>Largura máxima da folha das tiras de chumbo e a folga entre sprites (Tests/Golden/lead-strips).</summary>
        public const int StripSheetWidth = 1024, StripSheetGap = 2;

        /// <summary>Largura máxima da folha dos efeitos das peças e a folga entre canvases (Tests/Golden/piece-effects).</summary>
        public const int EffectSheetWidth = 1024, EffectSheetGap = 2;

        // Passes do WindowArtPaint e do WindowArtGlass (ordem nos .shader).
        private const int SilhouetteFill = 0, SilhouetteOnce = 1, ClearOnce = 2, SetRegion = 3, RegionOnce = 4,
            ClearRegion = 5, SilhouetteOver = 6, SilhouetteMultiply = 7, SilhouetteScreen = 8;
        private const int GlassBase = 0, GlassJewelLight = 1, GlassSoftLight = 2;
        private const int BackCopy = 0, BackBlur = 1, BackComposite = 2;
        private const int EffectCopy = 0, EffectBlur = 1, EffectShadow = 2, EffectThickness = 3, EffectGlow = 4,
            EffectRelief = 5, EffectDownsample = 6, EffectUnpremultiply = 7, EffectSaturate = 8;

        private static readonly int ModeId = Shader.PropertyToID("_Mode");
        private static readonly int ColorAId = Shader.PropertyToID("_ColorA");
        private static readonly int ColorBId = Shader.PropertyToID("_ColorB");
        private static readonly int ColorCId = Shader.PropertyToID("_ColorC");
        private static readonly int ColorDId = Shader.PropertyToID("_ColorD");
        private static readonly int StopsId = Shader.PropertyToID("_Stops");
        private static readonly int StopCountId = Shader.PropertyToID("_StopCount");
        private static readonly int P0Id = Shader.PropertyToID("_P0");
        private static readonly int P1Id = Shader.PropertyToID("_P1");
        private static readonly int PremultiplyId = Shader.PropertyToID("_Premultiply");
        private static readonly int GlassTypeId = Shader.PropertyToID("_GlassType");
        private static readonly int LitId = Shader.PropertyToID("_Lit");
        private static readonly int KId = Shader.PropertyToID("_K");
        private static readonly int BoundsId = Shader.PropertyToID("_Bounds");
        private static readonly int OffsetsId = Shader.PropertyToID("_Offsets");
        private static readonly int SoftOffsetId = Shader.PropertyToID("_SoftOffset");
        private static readonly int ArtCopyId = Shader.PropertyToID("_ArtCopy");
        private static readonly int BackSourceId = Shader.PropertyToID("_BackSource");
        private static readonly int BackNoiseId = Shader.PropertyToID("_BackNoise");
        private static readonly int SigmaId = Shader.PropertyToID("_Sigma");
        private static readonly int DirectionId = Shader.PropertyToID("_Direction");
        private static readonly int OriginId = Shader.PropertyToID("_Origin");
        private static readonly int EffectSourceId = Shader.PropertyToID("_EffectSource");
        private static readonly int EffectSourceSizeId = Shader.PropertyToID("_EffectSourceSize");
        private static readonly int MapId = Shader.PropertyToID("_Map");
        private static readonly int RectId = Shader.PropertyToID("_Rect");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int ShiftId = Shader.PropertyToID("_Shift");
        private static readonly int FootprintId = Shader.PropertyToID("_Footprint");

        private readonly Material _paint;
        private readonly Material _glass;
        private readonly Material _back;
        private readonly Material _effect;
        private readonly Material _mask;
        private readonly Material _sprites;
        private Texture2D _noise;
        private readonly int _msaa;
        private readonly double _maxChordError;
        private readonly MaterialPropertyBlock _props = new MaterialPropertyBlock();

        public WindowArtRenderer(WindowArtStyle style)
        {
            _paint = new Material(style.PaintShader) { hideFlags = HideFlags.HideAndDontSave };
            _glass = new Material(style.GlassShader) { hideFlags = HideFlags.HideAndDontSave };
            if (style.BackShader != null)
                _back = new Material(style.BackShader) { hideFlags = HideFlags.HideAndDontSave };
            if (style.EffectShader != null)
                _effect = new Material(style.EffectShader) { hideFlags = HideFlags.HideAndDontSave };
            if (style.TableMaskShader != null)
                _mask = new Material(style.TableMaskShader) { hideFlags = HideFlags.HideAndDontSave };
            if (style.TableSpritesShader != null)
                _sprites = new Material(style.TableSpritesShader) { hideFlags = HideFlags.HideAndDontSave };
            _glass.SetTexture("_Clouds", style.OpalescentClouds);
            _glass.SetTexture("_Streaks", style.OpalescentStreaks);
            _glass.SetTexture("_Hammered", style.Hammered);
            _glass.SetTexture("_Hatch", style.PaintedHatch);
            _glass.SetTexture("_Cathedral", style.Cathedral);
            _glass.SetTexture("_SoftLight", style.SoftLight);
            // D03 · as texturas da sujeira das peças soltas, na ordem do HTML (N9: poeira, fuligem, musgo, sal, cera).
            if (_sprites != null)
                for (var k = 0; k < DirtKindOrder.Length; k++)
                    _sprites.SetTexture(DirtIds[k], style.Dirt(DirtKindOrder[k]));
            _msaa = math.max(1, style.MsaaSamples);
            _maxChordError = style.MaxChordError;
        }

        /// <summary>Escala máxima da arte para o lado maior caber em 2700 px (HTML: d5).</summary>
        public static double ClampScale(StainedGlass glass, double k) =>
            math.min(k, MaxArtSide / math.max(glass.Width, glass.Height));

        /// <summary>
        /// A arte do vitral em <paramref name="k"/> px por px do desenho (já limitada por <see cref="ClampScale"/>),
        /// com a mesa de luz acesa ou apagada. Quem chama é dono da textura (Release/Destroy).
        /// </summary>
        public RenderTexture Render(StainedGlass glass, double k, bool lit) => Render(glass, k, lit, true, null);

        /// <summary>
        /// A arte com o sprite de cada peça de vidro no lugar (HTML: a6 para cada peça, desenhado em bb · k): a arte do
        /// vitral recortada por peça com o acabamento da borda do corte. As peças se encaixam sem sobra, então uma
        /// textura serve a todas; cada peça mostra o pedaço dela (<see cref="PieceSpriteLayout"/>). Escala da mesa
        /// vezes <paramref name="quality"/>. No corte de chumbo dos desenhos v10 a arte vem sem chumbo (gw10_a6).
        /// Com <paramref name="highContrast"/> cada peça ganha o contorno claro e escuro da opção de alto contraste.
        /// Quem chama é dono da textura (Release/Destroy).
        /// </summary>
        public RenderTexture RenderPieces(StainedGlass glass, CutKind cut, IReadOnlyList<CutPiece> pieces, double quality,
            bool lit, bool highContrast = false)
        {
            var k = ClampScale(glass, PieceSpriteLayout.BoardScale(glass) * quality);
            var leadless = glass.OnePiecePerRegion && cut == CutKind.Lead; // HTML: e.v10 && corte === "chumbo"
            using var plan = new PiecePlan(glass, cut, pieces, k, quality, lit, leadless, highContrast, _maxChordError);
            return Render(glass, k, lit, !leadless, (cmd, r) => plan.Draw(cmd, r));
        }

        /// <summary>
        /// O verso de cada peça no lugar (HTML: f9 do sprite de cada peça), a partir da arte recortada das peças
        /// (<paramref name="front"/>, de <see cref="RenderPieces"/> com os mesmos <paramref name="pieces"/> e
        /// <paramref name="quality"/>; acesa ou apagada como ela). Cada peça sai desfocada sozinha, escurecida, com um
        /// véu claro e o grão (<see cref="PieceBackNoise"/>), e recortada por ela mesma. Quem desenha a peça virada
        /// espelha. Quem chama é dono da textura (Release/Destroy).
        /// </summary>
        public RenderTexture RenderPieceBacks(RenderTexture front, StainedGlass glass, IReadOnlyList<CutPiece> pieces,
            double quality)
        {
            if (_back == null) throw new InvalidOperationException("WindowArtStyle sem o shader do verso.");
            var k = ClampScale(glass, PieceSpriteLayout.BoardScale(glass) * quality);
            int w = front.width, h = front.height;
            var output = new RenderTexture(w, h, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None)
            {
                name = $"WindowArtBack_{glass.Id}",
                useMipMap = true,
                autoGenerateMips = false,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
            };
            output.Create();
            var msaaDesc = new RenderTextureDescriptor(w, h, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None)
                { msaaSamples = _msaa };
            var plainDesc = new RenderTextureDescriptor(w, h, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None);
            var copy = RenderTexture.GetTemporary(msaaDesc);
            var backs = RenderTexture.GetTemporary(msaaDesc);
            var a = RenderTexture.GetTemporary(plainDesc);
            var b = RenderTexture.GetTemporary(plainDesc);
            // O resolve do MSAA não cria o destino: uma temporária nova ainda não existe na GPU.
            foreach (var t in new[] { copy, backs, a, b }) t.Create();

            var clipsB = new ArtMeshBuilder();
            var clips = pieces.Select(p => clipsB.Add(Triangulator.Triangulate(
                p.Polygons.Select(poly => poly.Select(v => v * k).ToArray()).ToArray()))).ToList();
            var quad = clipsB.Add(new TriangleMesh(
                new[] { new double2(0, 0), new double2(w, 0), new double2(w, h), new double2(0, h) },
                new[] { 0, 2, 1, 0, 3, 2 }));
            var meshes = clipsB.Build("PieceBacks");
            var cmd = new CommandBuffer { name = "PieceBacks " + glass.Id };
            try
            {
                cmd.SetGlobalTexture(BackNoiseId, Noise());
                cmd.SetRenderTarget(backs);
                cmd.ClearRenderTarget(false, true, Color.clear);
                foreach (var batch in PieceBackBatches.Build(glass, pieces, quality))
                {
                    // As peças do grupo sozinhas, com a borda antisserrilhada.
                    cmd.SetRenderTarget(copy);
                    cmd.ClearRenderTarget(false, true, Color.clear);
                    SetCanvasMatrices(cmd, w, h);
                    cmd.SetGlobalTexture(BackSourceId, front);
                    foreach (var i in batch.Pieces)
                        if (!clipsB.IsEmpty(clips[i])) cmd.DrawMesh(meshes, Matrix4x4.identity, _back, clips[i], BackCopy);
                    Resolve(cmd, copy, a);

                    // Desfoque separável: a -> b na horizontal, b -> a na vertical.
                    Blur(cmd, meshes, quad, a, b, Vector2.right, batch.Blur, w, h);
                    Blur(cmd, meshes, quad, b, a, Vector2.up, batch.Blur, w, h);

                    // O verso de cada peça, recortado por ela.
                    cmd.SetRenderTarget(backs);
                    SetCanvasMatrices(cmd, w, h);
                    cmd.SetGlobalTexture(BackSourceId, a);
                    foreach (var i in batch.Pieces)
                    {
                        if (clipsB.IsEmpty(clips[i])) continue;
                        var l = PieceSpriteLayout.For(glass, pieces[i], quality);
                        _props.Clear();
                        _props.SetVector(OriginId, new Vector4((float)(l.X * l.K), (float)(l.Y * l.K), 0, 0));
                        cmd.DrawMesh(meshes, Matrix4x4.identity, _back, clips[i], BackComposite, _props);
                    }
                }
                Resolve(cmd, backs, output);
                cmd.GenerateMips(output);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                DestroyObject(meshes);
                RenderTexture.ReleaseTemporary(copy);
                RenderTexture.ReleaseTemporary(backs);
                RenderTexture.ReleaseTemporary(a);
                RenderTexture.ReleaseTemporary(b);
            }
            return output;
        }

        private void Blur(CommandBuffer cmd, Mesh meshes, int quad, RenderTexture from, RenderTexture to,
            Vector2 direction, int sigma, int w, int h)
        {
            cmd.SetRenderTarget(to);
            SetCanvasMatrices(cmd, w, h);
            cmd.SetGlobalTexture(BackSourceId, from);
            _props.Clear();
            _props.SetFloat(SigmaId, sigma);
            _props.SetVector(DirectionId, direction);
            cmd.DrawMesh(meshes, Matrix4x4.identity, _back, quad, BackBlur, _props);
        }

        /// <summary>
        /// Os sprites das tiras de chumbo do corte de estrutura (HTML: a6 com tipo "chumbo"), cada um no seu lugar
        /// numa folha (<paramref name="sheet"/>, <see cref="PieceSpriteSheet"/>): halo claro, sombra, corpo do chumbo
        /// e fio de luz deslocado, traços redondos sobre as linhas do painel, recortados pela caixa do sprite. Cada
        /// sprite fica na mesma fração de pixel que o canvas do HTML. A tira é igual com a mesa de luz acesa ou
        /// apagada. Quem chama é dono da textura (Release/Destroy).
        /// </summary>
        public RenderTexture RenderLeadStrips(StainedGlass glass, IReadOnlyList<LeadPanel> panels, double quality,
            out PieceSpriteSheet sheet)
        {
            var k = ClampScale(glass, PieceSpriteLayout.BoardScale(glass) * quality);
            var layouts = panels.Select(p => PieceSpriteLayout.ForLines(glass, p.Lines, quality)).ToList();
            sheet = PieceSpriteSheet.Pack(layouts.Select(l => new int2(l.PixelWidth, l.PixelHeight)).ToList(),
                StripSheetWidth, StripSheetGap);
            int w = math.max(1, sheet.Size.x), h = math.max(1, sheet.Size.y);
            var output = new RenderTexture(w, h, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None)
            {
                name = $"LeadStrips_{glass.Id}",
                useMipMap = true,
                autoGenerateMips = false,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
            };
            output.Create();
            var target = RenderTexture.GetTemporary(new RenderTextureDescriptor(w, h, GraphicsFormat.R8G8B8A8_UNorm,
                GraphicsFormat.D24_UNorm_S8_UInt) { msaaSamples = _msaa });
            target.Create();

            // HTML: a6, d = largura do chumbo · k; os traços são um caminho só com todas as linhas (abertas).
            var d = glass.LeadWidth * k;
            var layers = new[]
            {
                (width: d * 2 + 2.2 * quality, color: Rgba(255, 240, 214, .78), offset: 0.0),
                (width: d * 2 + .6 * quality, color: Rgba(0, 0, 0, .55), offset: 0.0),
                (width: d * 2, color: Rgba(StripBody), offset: 0.0),
                (width: math.max(1, quality), color: Rgba(255, 255, 255, .22), offset: -.6 * quality),
            };
            var fillsB = new ArtMeshBuilder();
            var strokesB = new ArtMeshBuilder();
            var sheetQuad = fillsB.Add(Rect(0, 0, w, h));
            var strips = new List<(int rect, int[] strokes)>();
            for (var i = 0; i < panels.Count; i++)
            {
                var l = layouts[i];
                var slot = sheet.Slots[i];
                // Do desenho para a folha: escala k e o canto da caixa (X·k, Y·k) no canto do slot.
                var shift = new double2(slot.x - l.X * k, slot.y - l.Y * k);
                var lines = panels[i].Lines.Select(line => line.Select(p => p * k + shift).ToArray()).ToList();
                var rect = fillsB.Add(Rect(slot.x, slot.y, l.PixelWidth, l.PixelHeight));
                var strokes = layers.Select(layer => strokesB.Add(StrokeGeometry.Capsules(lines, false, layer.width,
                    StrokeGeometry.SegmentsFor(layer.width / 2, _maxChordError)))).ToArray();
                strips.Add((rect, strokes));
            }
            var fills = fillsB.Build("LeadStripRects");
            var strokeMesh = strokesB.Build("LeadStripStrokes");
            var cmd = new CommandBuffer { name = "LeadStrips " + glass.Id };
            try
            {
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(true, true, Color.clear);
                SetCanvasMatrices(cmd, w, h);
                // A folha toda vale como "silhueta" (transparente); cada slot recorta os traços da sua tira.
                Solid(cmd, fills, sheetQuad, SilhouetteFill, Vector4.zero);
                foreach (var (rect, strokes) in strips)
                {
                    Solid(cmd, fills, rect, SetRegion, Vector4.zero);
                    for (var j = 0; j < layers.Length; j++)
                        if (!strokesB.IsEmpty(strokes[j]))
                            Stroke(cmd, strokeMesh, strokes[j], RegionOnce, layers[j].color,
                                new Vector2((float)layers[j].offset, (float)layers[j].offset));
                    Solid(cmd, fills, rect, ClearRegion, Vector4.zero);
                }
                Resolve(cmd, target, output);
                cmd.GenerateMips(output);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                DestroyObject(fills);
                DestroyObject(strokeMesh);
                RenderTexture.ReleaseTemporary(target);
            }
            return output;
        }

        /// <summary>
        /// Um efeito de cada peça de vidro (<see cref="PieceEffect"/>), cada um no seu canvas, os canvases lado a lado
        /// numa folha (<paramref name="sheet"/>, <see cref="PieceSpriteSheet"/>), a partir da arte recortada das
        /// peças (<paramref name="front"/>, de <see cref="RenderPieces"/> com os mesmos <paramref name="pieces"/> e
        /// <paramref name="quality"/>): sombra da peça erguida (ct) e da solta (gwSombraC), espessura (gwSilueta), luz
        /// colorida (lt) e relevo (Hc). Tamanho, margem e desfoque de cada canvas em <see cref="PieceEffectLayout"/>.
        /// Quem chama é dono da textura (Release/Destroy).
        /// </summary>
        public RenderTexture RenderPieceEffects(RenderTexture front, StainedGlass glass, IReadOnlyList<CutPiece> pieces,
            double quality, PieceEffect effect, out PieceSpriteSheet sheet)
        {
            if (_effect == null) throw new InvalidOperationException("WindowArtStyle sem o shader dos efeitos.");
            var k = ClampScale(glass, PieceSpriteLayout.BoardScale(glass) * quality);
            var boardScale = PieceSpriteLayout.BoardScale(glass);
            var sprites = pieces.Select(p => PieceSpriteLayout.For(glass, p, quality)).ToList();
            var layouts = sprites.Select(l => PieceEffectLayout.For(effect, l.PixelWidth, l.PixelHeight, quality,
                PieceEffectLayout.ReliefScale(l, boardScale))).ToList();
            sheet = PieceSpriteSheet.Pack(layouts.Select(l => new int2(l.Width, l.Height)).ToList(), EffectSheetWidth,
                EffectSheetGap);
            // Cada peça vai para o canvas dela: o sprite em Draw (drawImage com escala), o canvas no slot da folha.
            var meshB = new ArtMeshBuilder();
            var clips = new List<int>();
            var maps = new List<Vector4>();
            for (var i = 0; i < pieces.Count; i++)
            {
                var l = sprites[i];
                var e = layouts[i];
                var slot = sheet.Slots[i];
                var scale = new double2(e.Draw.z / l.PixelWidth, e.Draw.w / l.PixelHeight);
                var offset = new double2(slot.x + e.Draw.x, slot.y + e.Draw.y) - new double2(l.X, l.Y) * k * scale;
                clips.Add(meshB.Add(Triangulator.Triangulate(pieces[i].Polygons
                    .Select(poly => poly.Select(v => v * k * scale + offset).ToArray()).ToArray())));
                maps.Add(new Vector4((float)scale.x, (float)scale.y, (float)offset.x, (float)offset.y));
            }
            return RenderEffects(front, effect, layouts, sheet, meshB, clips, maps, $"{effect}_{glass.Id}");
        }

        /// <summary>
        /// D04 · um efeito (<see cref="PieceEffectLayout"/>) de cada tira de chumbo de <paramref name="lead"/>, numa
        /// folha (<paramref name="sheet"/>), a partir do sprite da tira (HTML: ct(i.lit) da tira na mão). Quem chama é
        /// dono da textura.
        /// </summary>
        public RenderTexture RenderLeadEffects(LeadStripArt lead, PieceEffect effect, out PieceSpriteSheet sheet)
        {
            if (_effect == null) throw new InvalidOperationException("WindowArtStyle sem o shader dos efeitos.");
            var layouts = lead.Layouts.Select(l => PieceEffectLayout.For(effect, l.PixelWidth, l.PixelHeight,
                lead.Quality, 0)).ToList();
            sheet = PieceSpriteSheet.Pack(layouts.Select(l => new int2(l.Width, l.Height)).ToList(), EffectSheetWidth,
                EffectSheetGap);
            // O sprite inteiro da tira (transparente fora dela) em Draw, lido do slot dela na folha das tiras.
            var meshB = new ArtMeshBuilder();
            var clips = new List<int>();
            var maps = new List<Vector4>();
            for (var i = 0; i < layouts.Count; i++)
            {
                var src = lead.Slot(i);
                var e = layouts[i];
                var slot = sheet.Slots[i];
                var scale = new double2(e.Draw.z / src.z, e.Draw.w / src.w);
                var at = new double2(slot.x + e.Draw.x, slot.y + e.Draw.y);
                var offset = at - src.xy * scale;
                clips.Add(meshB.Add(Rect(at.x, at.y, e.Draw.z, e.Draw.w)));
                maps.Add(new Vector4((float)scale.x, (float)scale.y, (float)offset.x, (float)offset.y));
            }
            return RenderEffects(lead.Texture, effect, layouts, sheet, meshB, clips, maps, $"{effect}_Lead");
        }

        // Copia cada sprite (clips, com o mapa canvas → fonte) para o canvas dele na folha, desfoca dentro de cada
        // canvas e aplica o passo final do efeito.
        private RenderTexture RenderEffects(RenderTexture front, PieceEffect effect,
            List<PieceEffectLayout> layouts, PieceSpriteSheet sheet, ArtMeshBuilder meshB, List<int> clips,
            List<Vector4> maps, string name)
        {
            int w = math.max(1, sheet.Size.x), h = math.max(1, sheet.Size.y);
            var output = NewOutput(w, h, "PieceEffect_" + name);
            var msaaDesc = new RenderTextureDescriptor(w, h, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None)
                { msaaSamples = _msaa };
            var plainDesc = new RenderTextureDescriptor(w, h, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None);
            var copy = RenderTexture.GetTemporary(msaaDesc);
            var a = RenderTexture.GetTemporary(plainDesc);
            var b = RenderTexture.GetTemporary(plainDesc);
            foreach (var t in new[] { copy, a, b }) t.Create();

            var rects = new List<int>();
            for (var i = 0; i < layouts.Count; i++)
                rects.Add(meshB.Add(Rect(sheet.Slots[i].x, sheet.Slots[i].y, layouts[i].Width, layouts[i].Height)));
            var meshes = meshB.Build("PieceEffects");
            var cmd = new CommandBuffer { name = "PieceEffects " + name };
            try
            {
                cmd.SetRenderTarget(copy);
                cmd.ClearRenderTarget(false, true, Color.clear);
                SetCanvasMatrices(cmd, w, h);
                SetEffectSource(cmd, front);
                for (var i = 0; i < layouts.Count; i++)
                {
                    if (meshB.IsEmpty(clips[i])) continue;
                    _props.Clear();
                    _props.SetVector(MapId, maps[i]);
                    cmd.DrawMesh(meshes, Matrix4x4.identity, _effect, clips[i], EffectCopy, _props);
                }
                Resolve(cmd, copy, a);

                var blur = layouts.Count > 0 ? layouts[0].Blur : 0; // o mesmo para todas as peças do efeito
                if (blur > 0)
                {
                    // Desfoque separável dentro de cada canvas: a -> b na horizontal, b -> a na vertical.
                    EffectPass(cmd, meshes, rects, sheet, layouts, a, b, w, h, EffectBlur, blur, Vector2.right);
                    EffectPass(cmd, meshes, rects, sheet, layouts, b, a, w, h, EffectBlur, blur, Vector2.up);
                }

                cmd.SetRenderTarget(output);
                cmd.ClearRenderTarget(false, true, Color.clear);
                SetCanvasMatrices(cmd, w, h);
                SetEffectSource(cmd, a);
                for (var i = 0; i < layouts.Count; i++)
                {
                    var e = layouts[i];
                    var slot = sheet.Slots[i];
                    _props.Clear();
                    _props.SetVector(RectId, new Vector4(slot.x, slot.y, slot.x + e.Width, slot.y + e.Height));
                    var pass = EffectShadow;
                    switch (effect)
                    {
                        case PieceEffect.LiftShadow:
                            _props.SetVector(ColorId, Rgba(8, 4, 2, .6)); // HTML: ct
                            break;
                        case PieceEffect.LooseShadow:
                            _props.SetVector(ColorId, Rgba(8, 4, 2, .58)); // HTML: gwSombraC
                            break;
                        case PieceEffect.Thickness:
                            pass = EffectThickness;
                            _props.SetVector(ColorId, Rgba(10, 5, 2, .62)); // HTML: gwSilueta
                            break;
                        case PieceEffect.Glow:
                            pass = EffectGlow;
                            break;
                        default:
                            // HTML: Hc, gradiente de (r, r) a (r + W, r + H) no canvas.
                            pass = EffectRelief;
                            _props.SetVector(P0Id, new Vector2((float)(slot.x + e.Draw.x), (float)(slot.y + e.Draw.y)));
                            _props.SetVector(P1Id, new Vector2((float)(slot.x + e.Draw.x + e.Draw.z),
                                (float)(slot.y + e.Draw.y + e.Draw.w)));
                            _props.SetFloat(ShiftId, e.RimShift);
                            break;
                    }
                    cmd.DrawMesh(meshes, Matrix4x4.identity, _effect, rects[i], pass, _props);
                }
                cmd.GenerateMips(output);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                DestroyObject(meshes);
                RenderTexture.ReleaseTemporary(copy);
                RenderTexture.ReleaseTemporary(a);
                RenderTexture.ReleaseTemporary(b);
            }
            return output;
        }

        /// <summary>
        /// O bloom da mesa (HTML: ftq_bloom) sobre a camada do vidro (<paramref name="glassLayer"/>, as peças acesas
        /// no lugar): reduzida a <see cref="BoardBloom.Size"/> e desfocada <see cref="BoardBloom.Blur"/> px. Quem
        /// desenha soma em screen com <see cref="BoardBloom.Alpha"/>. Quem chama é dono da textura (Release/Destroy).
        /// </summary>
        public RenderTexture RenderBloom(RenderTexture glassLayer)
        {
            if (_effect == null) throw new InvalidOperationException("WindowArtStyle sem o shader dos efeitos.");
            var size = BoardBloom.Size(new int2(glassLayer.width, glassLayer.height));
            int w = size.x, h = size.y;
            var output = NewOutput(w, h, "BoardBloom");
            var desc = new RenderTextureDescriptor(w, h, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None);
            var a = RenderTexture.GetTemporary(desc);
            var b = RenderTexture.GetTemporary(desc);
            foreach (var t in new[] { a, b }) t.Create();
            var meshB = new ArtMeshBuilder();
            var quad = meshB.Add(Rect(0, 0, w, h));
            var meshes = meshB.Build("BoardBloom");
            var cmd = new CommandBuffer { name = "BoardBloom" };
            try
            {
                // Redução: cada pixel é a média da área da camada que cai nele (drawImage para w × h).
                cmd.SetRenderTarget(a);
                SetCanvasMatrices(cmd, w, h);
                SetEffectSource(cmd, glassLayer);
                _props.Clear();
                _props.SetVector(FootprintId, new Vector4((float)glassLayer.width / w, (float)glassLayer.height / h));
                cmd.DrawMesh(meshes, Matrix4x4.identity, _effect, quad, EffectDownsample, _props);

                // Desfoque: fora da textura é transparente, como no canvas.
                var rect = new Vector4(0, 0, w, h);
                foreach (var (from, to, dir) in new[] { (a, b, Vector2.right), (b, a, Vector2.up) })
                {
                    cmd.SetRenderTarget(to);
                    SetEffectSource(cmd, from);
                    _props.Clear();
                    _props.SetVector(RectId, rect);
                    _props.SetFloat(SigmaId, BoardBloom.Blur);
                    _props.SetVector(DirectionId, dir);
                    cmd.DrawMesh(meshes, Matrix4x4.identity, _effect, quad, EffectBlur, _props);
                }

                cmd.SetRenderTarget(output);
                SetEffectSource(cmd, a);
                cmd.DrawMesh(meshes, Matrix4x4.identity, _effect, quad, EffectUnpremultiply);
                cmd.GenerateMips(output);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                DestroyObject(meshes);
                RenderTexture.ReleaseTemporary(a);
                RenderTexture.ReleaseTemporary(b);
            }
            return output;
        }

        // A fonte dos passes de efeito e o tamanho dela (o shader lê por pixel e precisa do limite).
        private static void SetEffectSource(CommandBuffer cmd, RenderTexture source)
        {
            cmd.SetGlobalTexture(EffectSourceId, source);
            cmd.SetGlobalVector(EffectSourceSizeId, new Vector4(source.width, source.height));
        }

        private void EffectPass(CommandBuffer cmd, Mesh meshes, List<int> rects, PieceSpriteSheet sheet,
            List<PieceEffectLayout> layouts, RenderTexture from, RenderTexture to, int w, int h, int pass, int sigma,
            Vector2 direction)
        {
            cmd.SetRenderTarget(to);
            cmd.ClearRenderTarget(false, true, Color.clear);
            SetCanvasMatrices(cmd, w, h);
            SetEffectSource(cmd, from);
            for (var i = 0; i < rects.Count; i++)
            {
                var slot = sheet.Slots[i];
                _props.Clear();
                _props.SetVector(RectId, new Vector4(slot.x, slot.y, slot.x + layouts[i].Width, slot.y + layouts[i].Height));
                _props.SetFloat(SigmaId, sigma);
                _props.SetVector(DirectionId, direction);
                cmd.DrawMesh(meshes, Matrix4x4.identity, _effect, rects[i], pass, _props);
            }
        }

        private static RenderTexture NewOutput(int w, int h, string name)
        {
            var output = new RenderTexture(w, h, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None)
            {
                name = name,
                useMipMap = true,
                autoGenerateMips = false,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
            };
            output.Create();
            return output;
        }

        private static TriangleMesh Rect(double x, double y, double w, double h) => new TriangleMesh(
            new[] { new double2(x, y), new double2(x + w, y), new double2(x + w, y + h), new double2(x, y + h) },
            new[] { 0, 2, 1, 0, 3, 2 });

        /// <summary>O grão do verso (HTML: qn), 96 × 96, lido por pixel na ordem em que o Core gera.</summary>
        private Texture2D Noise()
        {
            if (_noise != null) return _noise;
            var texels = PieceBackNoise.Generate(PieceBackNoise.Seed);
            _noise = new Texture2D(PieceBackNoise.Size, PieceBackNoise.Size, TextureFormat.RGBA32, false, true)
            {
                name = "PieceBackNoise",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
            };
            _noise.SetPixels32(texels.Select(t => new Color32(t.Gray, t.Gray, t.Gray, t.Alpha)).ToArray());
            _noise.Apply(false, true);
            return _noise;
        }

        private RenderTexture Render(StainedGlass glass, double k, bool lit, bool withLead,
            Action<CommandBuffer, WindowArtRenderer> extra)
        {
            k = ClampScale(glass, k);
            double artW = glass.Width * k, artH = glass.Height * k;
            int w = math.max(1, (int)math.ceil(artW)), h = math.max(1, (int)math.ceil(artH));

            var output = new RenderTexture(w, h, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None)
            {
                name = $"WindowArt_{glass.Id}_{(lit ? "lit" : "unlit")}",
                useMipMap = true,
                autoGenerateMips = false,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
            };
            output.Create();
            var target = RenderTexture.GetTemporary(new RenderTextureDescriptor(w, h, GraphicsFormat.R8G8B8A8_UNorm,
                GraphicsFormat.D24_UNorm_S8_UInt) { msaaSamples = _msaa });

            var plan = new Plan(glass, k, lit, artW, artH, _maxChordError, withLead);
            var cmd = new CommandBuffer { name = "WindowArt " + glass.Id };
            try
            {
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(true, true, Color.clear);
                SetCanvasMatrices(cmd, w, h);
                // A saída serve também de cópia para a luz suave; o resolve final a regrava.
                plan.Draw(cmd, this, target, output);
                extra?.Invoke(cmd, this);
                Resolve(cmd, target, output);
                cmd.GenerateMips(output);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                plan.Dispose();
                RenderTexture.ReleaseTemporary(target);
            }
            return output;
        }

        public void Dispose()
        {
            DestroyObject(_paint);
            DestroyObject(_glass);
            DestroyObject(_back);
            DestroyObject(_effect);
            DestroyObject(_mask);
            DestroyObject(_sprites);
            DestroyObject(_noise);
        }

        private static void SetCanvasMatrices(CommandBuffer cmd, int w, int h)
        {
            // Espaço do canvas: (0, 0) no canto de cima à esquerda, y para baixo. O SetViewProjectionMatrices já
            // ajusta a projeção para a GPU e para a RenderTexture (não passar pelo GL.GetGPUProjectionMatrix).
            var proj = Matrix4x4.Ortho(0, w, h, 0, -1, 1);
            cmd.SetViewProjectionMatrices(Matrix4x4.identity, proj);
        }

        private void Resolve(CommandBuffer cmd, RenderTexture msaa, RenderTexture into)
        {
            if (_msaa > 1) cmd.ResolveAntiAliasedSurface(msaa, into);
            else cmd.CopyTexture(msaa, into);
        }

        private static void DestroyObject(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }

        private static Vector4 Rgba(string hex, double alpha = 1)
        {
            var c = GlassColors.Parse(hex);
            return new Vector4(c.x / 255f, c.y / 255f, c.z / 255f, (float)alpha);
        }

        private static Vector4 Rgba(ArtColor c) =>
            new Vector4((float)(c.R / 255), (float)(c.G / 255), (float)(c.B / 255), (float)c.A);

        private static Vector4 Rgba(int r, int g, int b, double alpha) =>
            new Vector4(r / 255f, g / 255f, b / 255f, (float)alpha);

        // ---- pintura ----

        private void Solid(CommandBuffer cmd, Mesh mesh, int subMesh, int pass, Vector4 color, Vector2 translate = default)
        {
            _props.Clear();
            _props.SetFloat(ModeId, 0);
            _props.SetVector(ColorAId, color);
            cmd.DrawMesh(mesh, Matrix4x4.Translate(translate), _paint, subMesh, pass, _props);
        }

        private void Gradient(CommandBuffer cmd, Mesh mesh, int subMesh, int pass, bool radial, Vector2 p0, Vector2 p1,
            float[] stops, Vector4[] colors, bool premultiply = false)
        {
            _props.Clear();
            _props.SetFloat(ModeId, radial ? 2 : 1);
            var s = new Vector4(1, 1, 1, 1);
            for (var i = 0; i < stops.Length; i++) s[i] = stops[i];
            _props.SetVector(StopsId, s);
            _props.SetFloat(StopCountId, stops.Length);
            _props.SetVector(ColorAId, colors[0]);
            _props.SetVector(ColorBId, colors[math.min(1, colors.Length - 1)]);
            _props.SetVector(ColorCId, colors[math.min(2, colors.Length - 1)]);
            _props.SetVector(ColorDId, colors[math.min(3, colors.Length - 1)]);
            _props.SetVector(P0Id, p0);
            _props.SetVector(P1Id, p1);
            _props.SetFloat(PremultiplyId, premultiply ? 1 : 0);
            cmd.DrawMesh(mesh, Matrix4x4.identity, _paint, subMesh, pass, _props);
        }

        /// <summary>Um traço do canvas: pinta cada pixel uma vez (passe "Once") e limpa o bit do stencil depois.</summary>
        private void Stroke(CommandBuffer cmd, Mesh mesh, int subMesh, int oncePass, Vector4 color, Vector2 translate = default)
        {
            Solid(cmd, mesh, subMesh, oncePass, color, translate);
            Solid(cmd, mesh, subMesh, ClearOnce, Vector4.zero, translate);
        }

        /// <summary>
        /// As malhas de um vitral numa escala, e a ordem em que o HTML pinta. Construído a cada render: a arte é
        /// desenhada uma vez por (vitral, escala, acesa/apagada) e guardada, como o cache T3 do HTML.
        /// </summary>
        private sealed class Plan : IDisposable
        {
            private readonly StainedGlass _glass;
            private readonly double _k;
            private readonly bool _lit;
            private readonly double _artW, _artH;
            private readonly double _err;
            private readonly bool _withLead;

            private readonly ArtMeshBuilder _fillsB = new ArtMeshBuilder();
            private readonly ArtMeshBuilder _strokesB = new ArtMeshBuilder();
            private Mesh _fills, _strokes;

            private int _silhouette, _quad;
            private readonly List<RegionPlan> _regions = new List<RegionPlan>();
            private readonly List<int> _paint = new List<int>();
            private int _leadBody, _leadCore, _leadLight, _knots = -1, _knotRings, _knotGlints;
            private int _frameOuter, _frameCore, _frameLight;
            private readonly List<ShapePlan> _details = new List<ShapePlan>();
            private readonly List<ShapePlan> _motif = new List<ShapePlan>();

            private readonly int _seed;

            /// <param name="seed">A semente da primeira região; as outras seguem (HTML: s do Ei).</param>
            public Plan(StainedGlass glass, double k, bool lit, double artW, double artH, double maxChordError,
                bool withLead, int seed = 0)
            {
                _seed = seed;
                _withLead = withLead;
                _glass = glass;
                _k = k;
                _lit = lit;
                _artW = artW;
                _artH = artH;
                _err = maxChordError;
                Build();
            }

            private double2[] Scaled(double2[] pts) => pts.Select(p => p * _k).ToArray();

            private TriangleMesh Capsules(IEnumerable<double2[]> paths, bool closed, double width) =>
                StrokeGeometry.Capsules(paths, closed, width, StrokeGeometry.SegmentsFor(width / 2, _err));

            private void Build()
            {
                var silhouette = Scaled(_glass.Silhouette);
                _silhouette = _fillsB.Add(Triangulator.Triangulate(new[] { silhouette }));
                _quad = _fillsB.Add(new TriangleMesh(
                    new[] { new double2(0, 0), new double2(_artW, 0), new double2(_artW, _artH), new double2(0, _artH) },
                    new[] { 0, 2, 1, 0, 3, 2 }));

                var leadWidth = _glass.LeadWidth * _k;
                var bevel = math.max(.8, 1.1 * _k);
                var scaledRegions = new List<double2[]>();
                for (var i = 0; i < _glass.Regions.Count; i++)
                {
                    var region = _glass.Regions[i];
                    var pts = Scaled(region.Points);
                    scaledRegions.Add(pts);
                    _regions.Add(new RegionPlan(_glass, i, _k, pts, _fillsB.Add(Triangulator.Triangulate(new[] { pts })),
                        this, leadWidth, bevel, _seed + i));
                }

                foreach (var p in _glass.Paint) // grisalha: cada traço com a sua largura
                    _paint.Add(_strokesB.Add(Capsules(new[] { Scaled(p.Points) }, false, p.Width * _k)));

                var g = leadWidth;
                _leadBody = _strokesB.Add(Capsules(scaledRegions, true, g * 1.06));
                _leadCore = _strokesB.Add(Capsules(scaledRegions, true, g * .44));
                _leadLight = _strokesB.Add(Capsules(scaledRegions, true, math.max(.6, g * .14)));
                if (g >= 1.6)
                {
                    var r = g * .66;
                    var joints = LeadJoints.Build(_glass).Where(n => n.IsJoint).Select(n => n.Position * _k).ToList();
                    var n = StrokeGeometry.SegmentsFor(r, _err);
                    _knots = _strokesB.Add(StrokeGeometry.Capsules(joints.Select(j => new[] { j }), false, 2 * r, n));
                    _knotRings = _strokesB.Add(Capsules(joints.Select(j => Circle(j, r, n)), true, math.max(.5, g * .12)));
                    _knotGlints = _strokesB.Add(StrokeGeometry.Capsules(
                        joints.Select(j => new[] { j - new double2(r * .3, r * .3) }), false, 2 * r * .32,
                        StrokeGeometry.SegmentsFor(r * .32, _err)));
                }

                _frameOuter = _strokesB.Add(Capsules(new[] { silhouette }, true, 1.8 * g * 2));
                _frameCore = _strokesB.Add(Capsules(new[] { silhouette }, true, 1.8 * g * .8));
                _frameLight = _strokesB.Add(Capsules(new[] { silhouette }, true, math.max(.6, g * .25)));

                // Detalhes especiais (Ve) e motivo escondido (Se), desenhados pelo Core num canvas que gera malhas.
                var clips = new Dictionary<TriangleMesh, int>();
                var details = new ArtPathCanvas(_err);
                WindowDetails.Draw(details, _glass, _k);
                AddShapes(details.Shapes, _details, clips);
                var motif = new ArtPathCanvas(_err);
                HiddenMotifs.Draw(motif, _glass, _k);
                AddShapes(motif.Shapes, _motif, clips);

                _fills = _fillsB.Build("WindowArtFills");
                _strokes = _strokesB.Build("WindowArtStrokes");
            }

            internal int AddStroke(TriangleMesh m) => _strokesB.Add(m);

            private void AddShapes(IReadOnlyList<ArtShape> shapes, List<ShapePlan> into, Dictionary<TriangleMesh, int> clips)
            {
                foreach (var s in shapes)
                {
                    var clip = -1;
                    if (s.Clip != null && !clips.TryGetValue(s.Clip, out clip))
                        clips[s.Clip] = clip = _fillsB.Add(s.Clip);
                    into.Add(new ShapePlan(_strokesB.Add(s.Mesh), clip, s));
                }
            }

            /// <summary>
            /// Pinta as formas do canvas na ordem, cada uma uma vez por pixel (passe "Once"); as que dividem o mesmo
            /// recorte ligam a região no stencil uma vez só.
            /// </summary>
            private void DrawShapes(CommandBuffer cmd, WindowArtRenderer r, List<ShapePlan> shapes)
            {
                var active = -1;
                foreach (var s in shapes)
                {
                    if (s.Clip != active)
                    {
                        if (active >= 0) r.Solid(cmd, _fills, active, ClearRegion, Vector4.zero);
                        active = s.Clip;
                        if (active >= 0) r.Solid(cmd, _fills, active, SetRegion, Vector4.zero);
                    }
                    var pass = active >= 0 ? RegionOnce : SilhouetteOnce;
                    var g = s.Shape.Gradient;
                    if (g == null) r.Solid(cmd, _strokes, s.Mesh, pass, Rgba(s.Shape.Color));
                    else
                    {
                        // Só o gradiente radial concêntrico a partir do centro (o único que o Ve usa).
                        if (g.Radius0 != 0 || !g.Center0.Equals(g.Center1) || g.Stops.Count > 4)
                            throw new NotSupportedException("Gradiente radial não concêntrico ou com mais de 4 paradas.");
                        r.Gradient(cmd, _strokes, s.Mesh, pass, true, new Vector2((float)g.Center1.x, (float)g.Center1.y),
                            new Vector2((float)g.Radius1, 0), g.Stops.Select(t => (float)t.Offset).ToArray(),
                            g.Stops.Select(t => Rgba(t.Color)).ToArray());
                    }
                    r.Solid(cmd, _strokes, s.Mesh, ClearOnce, Vector4.zero);
                }
                if (active >= 0) r.Solid(cmd, _fills, active, ClearRegion, Vector4.zero);
            }

            internal TriangleMesh ClosedStroke(double2[] pts, double width) => Capsules(new[] { pts }, true, width);

            private static double2[] Circle(double2 c, double r, int n)
            {
                var pts = new double2[n];
                for (var i = 0; i < n; i++)
                {
                    var a = 2 * math.PI_DBL * i / n;
                    pts[i] = new double2(c.x + r * math.cos(a), c.y + r * math.sin(a));
                }
                return pts;
            }

            public void Draw(CommandBuffer cmd, WindowArtRenderer r, RenderTexture target, RenderTexture copy)
            {
                // Fundo escuro da silhueta (o vão entre os vidros), que liga o recorte da silhueta no stencil.
                r.Solid(cmd, _fills, _silhouette, SilhouetteFill, Rgba(LeadDark));

                // O vidro de cada região, até antes da luz suave.
                foreach (var region in _regions) region.DrawBase(cmd, r, _fills, _strokes, _lit);

                // Luz suave: lê a arte já pintada. As regiões não se sobrepõem, então dá para pintar todas as bases
                // antes e a luz suave de todas depois.
                r.Resolve(cmd, target, copy);
                cmd.SetGlobalTexture(ArtCopyId, copy);
                cmd.SetRenderTarget(target);
                SetCanvasMatrices(cmd, target.width, target.height);
                foreach (var region in _regions) region.DrawSoftLight(cmd, r, _fills, _lit);

                // Chanfro na borda de cada região (sombra e luz deslocadas, recortadas pela região).
                foreach (var region in _regions) region.DrawBevel(cmd, r, _fills, _strokes, _lit);

                // Detalhes especiais do V01/V10 (HTML: Ve), antes da grisalha.
                DrawShapes(cmd, r, _details);

                // Grisalha.
                foreach (var p in _paint)
                    if (!_strokesB.IsEmpty(p)) r.Stroke(cmd, _strokes, p, SilhouetteOnce, Rgba(InkBrown, .85));

                // Motivo escondido (HTML: Se), depois da grisalha e antes do chumbo.
                DrawShapes(cmd, r, _motif);

                // Chumbo: corpo escuro, alma cinza e fio de luz deslocado para cima e para a esquerda. Sem chumbo
                // (HTML: semChumbo) não há rede, nós nem moldura.
                var g = _glass.LeadWidth * _k;
                if (_withLead) DrawLead(cmd, r, g);

                // Faixa de reflexo diagonal (reflexo = .3).
                var d = math.sqrt(_artW * _artW + _artH * _artH);
                var x0 = -d * .3 + .3 * d * 1.3;
                r.Gradient(cmd, _fills, _quad, SilhouetteOver, false, new Vector2((float)(x0 - d * .08), 0),
                    new Vector2((float)(x0 + d * .08), (float)(d * .25)), new[] { 0f, .5f, 1f },
                    new[] { Rgba(255, 255, 255, 0), Rgba(255, 255, 255, .06), Rgba(255, 255, 255, 0) });

                // Moldura: perfil em U em volta da silhueta.
                if (_withLead)
                {
                    r.Stroke(cmd, _strokes, _frameOuter, SilhouetteOnce, Rgba(LeadDark));
                    r.Stroke(cmd, _strokes, _frameCore, SilhouetteOnce, Rgba(LeadCore));
                    r.Stroke(cmd, _strokes, _frameLight, SilhouetteOnce, Rgba(255, 255, 255, .14));
                }

                if (!_lit) DrawUnlitVeil(cmd, r);
            }

            /// <summary>
            /// D02 · só o vidro das regiões, sem chumbo, reflexo nem moldura, com o brilho em diagonal da folha por cima
            /// (HTML: textura da mesa de corte, Ei e o gradiente).
            /// </summary>
            public void DrawSheet(CommandBuffer cmd, WindowArtRenderer r, RenderTexture target, RenderTexture copy)
            {
                r.Solid(cmd, _fills, _silhouette, SilhouetteFill, Rgba(LeadDark));
                foreach (var region in _regions) region.DrawBase(cmd, r, _fills, _strokes, _lit);
                r.Resolve(cmd, target, copy);
                cmd.SetGlobalTexture(ArtCopyId, copy);
                cmd.SetRenderTarget(target);
                SetCanvasMatrices(cmd, target.width, target.height);
                foreach (var region in _regions) region.DrawSoftLight(cmd, r, _fills, _lit);
                foreach (var region in _regions) region.DrawBevel(cmd, r, _fills, _strokes, _lit);
                r.Gradient(cmd, _fills, _quad, SilhouetteOver, false, Vector2.zero,
                    new Vector2((float)_artW, (float)_artH), new[] { 0f, .5f, 1f },
                    new[] { Rgba(255, 255, 255, .16), Rgba(255, 255, 255, 0), Rgba(0, 0, 0, .12) });
            }

            private void DrawLead(CommandBuffer cmd, WindowArtRenderer r, double g)
            {
                r.Stroke(cmd, _strokes, _leadBody, SilhouetteOnce, Rgba(LeadDark));
                r.Stroke(cmd, _strokes, _leadCore, SilhouetteOnce, Rgba(LeadCore));
                r.Stroke(cmd, _strokes, _leadLight, SilhouetteOnce, Rgba(255, 255, 255, .16),
                    new Vector2((float)(-g * .12), (float)(-g * .12)));
                if (_knots >= 0 && !_strokesB.IsEmpty(_knots))
                {
                    r.Stroke(cmd, _strokes, _knots, SilhouetteOnce, Rgba(KnotColor));
                    r.Stroke(cmd, _strokes, _knotRings, SilhouetteOnce, Rgba(20, 18, 24, .6));
                    r.Stroke(cmd, _strokes, _knotGlints, SilhouetteOnce, Rgba(214, 214, 224, .45));
                }
            }

            private void DrawUnlitVeil(CommandBuffer cmd, WindowArtRenderer r)
            {
                // Vidro sem luz por trás: multiplica por um cinza e clareia com um véu frio na diagonal.
                r.Solid(cmd, _fills, _quad, SilhouetteMultiply, Rgba("#76707E"));
                r.Gradient(cmd, _fills, _quad, SilhouetteScreen, false, Vector2.zero,
                    new Vector2((float)_artW, (float)_artH), new[] { 0f, .45f, .62f, 1f },
                    new[]
                    {
                        Rgba(210, 214, 226, .20), Rgba(210, 214, 226, .04), Rgba(210, 214, 226, .10),
                        Rgba(210, 214, 226, 0),
                    }, true);
            }

            public void Dispose()
            {
                DestroyObject(_fills);
                DestroyObject(_strokes);
            }
        }

        /// <summary>
        /// O acabamento da borda de cada peça de vidro, recortado pela própria peça (HTML: a6 e gw10_a6, depois do
        /// drawImage da arte). Clássico e radial: traço escuro de corte e fio de luz deslocado. Chumbo e estrutura:
        /// borda de chumbo. Chumbo num desenho v10: borda lixada clara só nas arestas externas.
        /// </summary>
        private sealed class PiecePlan : IDisposable
        {
            private readonly ArtMeshBuilder _clipsB = new ArtMeshBuilder();
            private readonly ArtMeshBuilder _strokesB = new ArtMeshBuilder();
            private readonly List<(int clip, List<(int mesh, Vector4 color, Vector2 offset)> layers)> _pieces =
                new List<(int, List<(int, Vector4, Vector2)>)>();
            private const double ContrastWidth = 7, ContrastCoreWidth = 2;

            private readonly Mesh _clips, _strokes;

            public PiecePlan(StainedGlass glass, CutKind cut, IReadOnlyList<CutPiece> pieces, double k, double q,
                bool lit, bool leadless, bool highContrast, double err)
            {
                var d = glass.LeadWidth * k;
                foreach (var piece in pieces)
                {
                    var polys = piece.Polygons.Select(p => p.Select(v => v * k).ToArray()).ToArray();
                    var clip = _clipsB.Add(Triangulator.Triangulate(polys));
                    var layers = new List<(int, Vector4, Vector2)>();

                    void Add(IEnumerable<double2[]> paths, bool closed, double width, Vector4 color, double offset = 0) =>
                        layers.Add((_strokesB.Add(StrokeGeometry.Capsules(paths, closed, width,
                            StrokeGeometry.SegmentsFor(width / 2, err))), color, new Vector2((float)offset, (float)offset)));

                    if (leadless)
                    {
                        // HTML: gw10_a6. As peças dos desenhos v10 são uma região cada (v10.fixo), então o chumbo
                        // interno entre células da peça (polys.length > 1) nunca aparece na demo e não é portado.
                        var edges = PieceSpriteLayout.ExternalEdges(piece).Select(e => new[] { e.a * k, e.b * k }).ToList();
                        Add(edges, false, math.max(1, 1.3 * q), Rgba(20, 16, 24, .42));
                        Add(edges, false, math.max(1, 3.2 * q), lit ? Rgba(255, 255, 250, .62) : Rgba(240, 240, 246, .38),
                            -.5 * q);
                    }
                    else if (cut == CutKind.Lead || cut == CutKind.Structure)
                    {
                        Add(polys, true, d * 2, Rgba(LeadDark));
                        Add(polys, true, math.max(1, q), Rgba(255, 255, 255, .10));
                    }
                    else
                    {
                        Add(polys, true, 2.6 * q, Rgba(18, 16, 24, .62));
                        Add(polys, true, 1 * q, Rgba(255, 255, 255, .16), .8 * q);
                    }
                    // HTML: a6, nt (p9). Lá o traço sai metade para fora da peça; aqui a arte é uma só e ele é recortado
                    // por ela, então os traços são mais largos (Docs/desvios.md, H).
                    if (highContrast && !leadless)
                    {
                        Add(polys, true, ContrastWidth * q, Rgba(255, 255, 255, 1));
                        Add(polys, true, ContrastCoreWidth * q, Rgba(19, 17, 27, 1));
                    }
                    _pieces.Add((clip, layers));
                }
                _clips = _clipsB.Build("PieceClips");
                _strokes = _strokesB.Build("PieceStrokes");
            }

            public void Draw(CommandBuffer cmd, WindowArtRenderer r)
            {
                foreach (var (clip, layers) in _pieces)
                {
                    if (_clipsB.IsEmpty(clip)) continue;
                    r.Solid(cmd, _clips, clip, SetRegion, Vector4.zero);
                    foreach (var (mesh, color, offset) in layers)
                        if (!_strokesB.IsEmpty(mesh)) r.Stroke(cmd, _strokes, mesh, RegionOnce, color, offset);
                    r.Solid(cmd, _clips, clip, ClearRegion, Vector4.zero);
                }
            }

            public void Dispose()
            {
                DestroyObject(_clips);
                DestroyObject(_strokes);
            }
        }

        /// <summary>Uma forma do canvas (Ve/Se): a submalha dela, a do recorte (ou -1) e a pintura.</summary>
        private readonly struct ShapePlan
        {
            public ShapePlan(int mesh, int clip, ArtShape shape)
            {
                Mesh = mesh;
                Clip = clip;
                Shape = shape;
            }

            public int Mesh { get; }

            public int Clip { get; }

            public ArtShape Shape { get; }
        }

        /// <summary>Uma região: o tipo de vidro, as cores, os padrões e os traços do Ei.</summary>
        private sealed class RegionPlan
        {
            private readonly int _fill;
            private readonly int _type;
            private readonly Vector4 _bounds;
            private readonly Vector4 _a, _b, _c, _d;
            private readonly Vector4 _offsets, _softOffset;
            private readonly double _k;
            private readonly int _extra = -1;
            private readonly Vector4 _extraColor;
            private readonly int _bevelShadow, _bevelLight;
            private readonly float _bevel;

            public RegionPlan(StainedGlass glass, int index, double k, double2[] pts, int fill, Plan plan,
                double leadWidth, double bevel, int seed)
            {
                _fill = fill;
                _k = k;
                var region = glass.Regions[index];
                double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
                foreach (var p in region.Points)
                {
                    minX = math.min(minX, p.x);
                    minY = math.min(minY, p.y);
                    maxX = math.max(maxX, p.x);
                    maxY = math.max(maxY, p.y);
                }
                double bw = maxX - minX, bh = maxY - minY; // em px do desenho (HTML: _1)
                double x = minX * k, y = minY * k, w = bw * k, h = bh * k;
                _bounds = new Vector4((float)x, (float)y, (float)w, (float)h);

                var tint = GlassColors.RegionTint(glass, index, seed);
                var layers = GlassPatternLayers.For(region.Glass, seed);
                var patterns = layers.Where(l => l.Pattern != GlassPattern.SoftLight).ToList();
                if (patterns.Count > 0) _offsets = new Vector4((float)patterns[0].Offset.x, (float)patterns[0].Offset.y, 0, 0);
                if (patterns.Count > 1) _offsets.z = (float)patterns[1].Offset.x;
                if (patterns.Count > 1) _offsets.w = (float)patterns[1].Offset.y;
                var soft = layers.Last().Offset;
                _softOffset = new Vector4((float)soft.x, (float)soft.y, 0, 0);

                switch (region.Glass)
                {
                    case "opalescente":
                        _type = 1;
                        _a = Rgba(GlassColors.Lighten(tint, .16));
                        _b = Rgba(tint);
                        _c = Rgba(GlassColors.Mix(tint, "#E4DCD0", .6), .55);
                        break;
                    case "martelado":
                        _type = 2;
                        _a = Rgba(GlassColors.Lighten(tint, .08));
                        _b = Rgba(GlassColors.Darken(tint, .05));
                        break;
                    case "pintado":
                        _type = 3;
                        _a = Rgba(GlassColors.Lighten(tint, .2));
                        _extra = plan.AddStroke(plan.ClosedStroke(pts, math.max(3, math.min(w, h) * .28)));
                        _extraColor = Rgba(InkBrown, .28);
                        break;
                    case "joia":
                        _type = 4;
                        _a = Rgba(GlassColors.Lighten(tint, .6));
                        _b = Rgba(tint);
                        _c = Rgba(GlassColors.Darken(tint, .45));
                        _d = Rgba(GlassColors.Lighten(tint, .7), .7);
                        _extra = plan.AddStroke(plan.ClosedStroke(pts, math.max(1, 2.2 * k)));
                        _extraColor = Rgba(GlassColors.Darken(tint, .5));
                        break;
                    default: // catedral, dupla_face e qualquer outro
                        _type = 0;
                        _a = Rgba(GlassColors.Lighten(tint, .08));
                        _b = Rgba(GlassColors.Darken(tint, .05));
                        if (bw > 22 && bh > 22)
                        {
                            _extra = plan.AddStroke(StrokeGeometry.Line(new double2(x + w * .12, y + h * .62),
                                new double2(x + w * .62, y + h * .12), math.max(1, 1.6 * k)));
                            _extraColor = Rgba(255, 255, 255, .12);
                        }
                        break;
                }

                _bevel = (float)bevel;
                _bevelShadow = plan.AddStroke(plan.ClosedStroke(pts, leadWidth + 2.6 * bevel));
                _bevelLight = plan.AddStroke(plan.ClosedStroke(pts, leadWidth + 2.2 * bevel));
            }

            private void SetGlass(MaterialPropertyBlock props, bool lit)
            {
                props.Clear();
                props.SetFloat(GlassTypeId, _type);
                props.SetFloat(LitId, lit ? 1 : 0);
                props.SetFloat(KId, (float)_k);
                props.SetVector(BoundsId, _bounds);
                props.SetVector(ColorAId, _a);
                props.SetVector(ColorBId, _b);
                props.SetVector(ColorCId, _c);
                props.SetVector(ColorDId, _d);
                props.SetVector(OffsetsId, _offsets);
                props.SetVector(SoftOffsetId, _softOffset);
            }

            public void DrawBase(CommandBuffer cmd, WindowArtRenderer r, Mesh fills, Mesh strokes, bool lit)
            {
                SetGlass(r._props, lit);
                cmd.DrawMesh(fills, Matrix4x4.identity, r._glass, _fill, GlassBase, r._props); // liga a região
                if (_extra >= 0) r.Stroke(cmd, strokes, _extra, RegionOnce, _extraColor);
                if (_type == 4)
                {
                    SetGlass(r._props, lit);
                    cmd.DrawMesh(fills, Matrix4x4.identity, r._glass, _fill, GlassJewelLight, r._props);
                }
                r.Solid(cmd, fills, _fill, ClearRegion, Vector4.zero);
            }

            public void DrawSoftLight(CommandBuffer cmd, WindowArtRenderer r, Mesh fills, bool lit)
            {
                SetGlass(r._props, lit);
                cmd.DrawMesh(fills, Matrix4x4.identity, r._glass, _fill, GlassSoftLight, r._props);
            }

            public void DrawBevel(CommandBuffer cmd, WindowArtRenderer r, Mesh fills, Mesh strokes, bool lit)
            {
                r.Solid(cmd, fills, _fill, SetRegion, Vector4.zero);
                r.Stroke(cmd, strokes, _bevelShadow, RegionOnce, Rgba(0, 0, 0, .26), new Vector2(_bevel, _bevel));
                r.Stroke(cmd, strokes, _bevelLight, RegionOnce, Rgba(255, 255, 255, lit ? .34 : .16),
                    new Vector2(-_bevel, -_bevel));
                r.Solid(cmd, fills, _fill, ClearRegion, Vector4.zero);
            }
        }
    }
}
