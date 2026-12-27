using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Geometry;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Glasswright.Bench.Rendering
{
    // D13 · as peças soltas da mesa (HTML: _desenharPeca, gwRelPeca, Hc, ftq_imgPeca, f9, gwBrilho): as texturas de cada
    // peça (LoosePieceArt) e a camada das soltas na tela, que o shader TableSurface compõe por cima de tudo.
    public sealed partial class WindowArtRenderer
    {
        private const int SpritesPass = 0, MixPass = 1, BoxLidPass = 4, MultiplyPass = 5, ScreenPass = 6;
        private static readonly int LidId = Shader.PropertyToID("_Lid");
        private static readonly int LidCamId = Shader.PropertyToID("_LidCam");
        private static readonly int BoxRectId = Shader.PropertyToID("_BoxRect");
        private const int SourceShadow = 0, SourceThickness = 1, SourceRelief = 2, SourceReliefMixed = 3,
            SourceBack = 4, SourceFront = 5, SourceFrontUnlit = 7, SourceLiftShadow = 8, SourceGlow = 9,
            SourceLeadLiftShadow = 10;

        // Modo de cada passo da camada (TableSprites, draw.z).
        private const int ModeOver = 0, ModeSpecular = 1, ModeAdd = 2, ModeDirt = 3;

        private static readonly int[] SrcIds = Enumerable.Range(0, 11).Select(i => Shader.PropertyToID("_Src" + i))
            .ToArray();
        private static readonly int[] SrcSizeIds = Enumerable.Range(0, 11)
            .Select(i => Shader.PropertyToID("_SrcSize" + i)).ToArray();
        private static readonly int MixLitId = Shader.PropertyToID("_MixLit");
        private static readonly int MixUnlitId = Shader.PropertyToID("_MixUnlit");
        private static readonly int DirtMaskId = Shader.PropertyToID("_DirtMask");
        private static readonly int[] DirtIds = Enumerable.Range(0, 5).Select(i => Shader.PropertyToID("_Dirt" + i))
            .ToArray();
        private static readonly DirtKind[] DirtKindOrder =
            { DirtKind.Dust, DirtKind.Soot, DirtKind.Moss, DirtKind.Salt, DirtKind.Wax };

        /// <summary>
        /// As texturas das peças soltas a partir da arte das peças no lugar, acesa (<paramref name="frontLit"/>) e
        /// apagada (<paramref name="frontUnlit"/>), de <see cref="RenderPieces"/> com os mesmos
        /// <paramref name="pieces"/> e <paramref name="quality"/>: a sombra e a espessura saem da acesa (gwRelPeca); com a
        /// mesa acesa (<paramref name="lit"/>), o relevo da acesa e da mistura (ftq_mix: a apagada com ,4 da acesa) e o
        /// verso da acesa; apagada, o relevo e o verso da apagada.
        /// </summary>
        public LoosePieceArt RenderLooseArt(RenderTexture frontLit, RenderTexture frontUnlit, StainedGlass glass,
            IReadOnlyList<CutPiece> pieces, double quality, bool lit)
        {
            if (_sprites == null) throw new InvalidOperationException("WindowArtStyle sem o shader das peças soltas.");
            var shadow = RenderPieceEffects(frontLit, glass, pieces, quality, PieceEffect.LooseShadow,
                out var shadowSheet);
            var thickness = RenderPieceEffects(frontLit, glass, pieces, quality, PieceEffect.Thickness,
                out var thicknessSheet);
            // D04 · HTML: ct(i.lit), a sombra da peça erguida na mão.
            var liftShadow = RenderPieceEffects(frontLit, glass, pieces, quality, PieceEffect.LiftShadow,
                out var liftShadowSheet);
            RenderTexture relief, reliefMixed = null, back, glow = null;
            PieceSpriteSheet reliefSheet, glowSheet = null;
            if (lit)
            {
                // D04 · HTML: lt(i.lit), a luz colorida da peça erguida (só com a mesa acesa).
                glow = RenderPieceEffects(frontLit, glass, pieces, quality, PieceEffect.Glow, out glowSheet);
                relief = RenderPieceEffects(frontLit, glass, pieces, quality, PieceEffect.Relief, out reliefSheet);
                var mixed = RenderMix(frontLit, frontUnlit);
                try
                {
                    reliefMixed = RenderPieceEffects(mixed, glass, pieces, quality, PieceEffect.Relief, out _);
                }
                finally
                {
                    mixed.Release();
                    DestroyObject(mixed);
                }
                back = RenderPieceBacks(frontLit, glass, pieces, quality);
            }
            else
            {
                relief = RenderPieceEffects(frontUnlit, glass, pieces, quality, PieceEffect.Relief, out reliefSheet);
                back = RenderPieceBacks(frontUnlit, glass, pieces, quality);
            }
            var k = ClampScale(glass, PieceSpriteLayout.BoardScale(glass) * quality);
            var meshes = pieces.Select(p => Triangulator.Triangulate(p.Polygons)).ToList();
            return new LoosePieceArt(lit, quality, k, frontLit, frontUnlit, shadow, shadowSheet, thickness, thicknessSheet, relief,
                reliefMixed, reliefSheet, back, meshes, liftShadow, liftShadowSheet, glow, glowSheet);
        }

        /// <summary>
        /// Desenha em <paramref name="target"/> (a tela lógica com <paramref name="pixelRatio"/> px por px, alfa
        /// pré-multiplicado, transparente onde não há peça) as peças soltas <paramref name="loose"/>, na ordem da lista
        /// (de baixo para cima), vistas pela câmera (<paramref name="zoom"/>, <paramref name="camX"/>,
        /// <paramref name="camY"/>). <paramref name="centers"/> é o centro de cada peça no desenho. As tiras de chumbo
        /// soltas (<see cref="LoosePiece.IsLead"/>) saem da folha de <paramref name="lead"/>.
        /// D04 · com <paramref name="heldTarget"/>, as peças na mão vão para ela (a sombra erguida fica em
        /// <paramref name="target"/>), e a luz colorida delas vai para <paramref name="multiplyTarget"/> (o fator do
        /// multiply, 1 onde não há luz) e <paramref name="screenTarget"/> (o screen, 0 onde não há): quem compõe põe a
        /// luz entre as duas camadas (HTML: a sombra, a luz e a peça, nessa ordem). Sem elas, a luz não é desenhada.
        /// Sem <paramref name="sheen"/>, as peças ficam sem a faixa de brilho (HTML: gwBrilho no baixo consumo).
        /// </summary>
        public void RenderLooseLayer(RenderTexture target, LoosePieceArt art, StainedGlass glass,
            IReadOnlyList<CutPiece> pieces, IReadOnlyList<double2> centers, IReadOnlyList<LoosePiece> loose,
            double zoom, double camX, double camY, double pixelRatio, LeadStripArt lead = null, double lidOpen = 1,
            RenderTexture heldTarget = null, RenderTexture multiplyTarget = null, RenderTexture screenTarget = null,
            bool sheen = true)
        {
            if (_sprites == null) throw new InvalidOperationException("WindowArtStyle sem o shader das peças soltas.");
            var s = PieceSpriteLayout.BoardScale(glass);
            var q = art.Quality;
            var camera = new SpecularBand.Camera(zoom, camX, camY);
            // HTML: desenhar, as soltas paradas, a tampa da caixa de vidros e por fim as que estão na mão (arrastando).
            var resting = new LooseMesh(zoom, camX, camY, pixelRatio);
            var heldUnder = new LooseMesh(zoom, camX, camY, pixelRatio); // D04 · as sombras erguidas
            var held = new LooseMesh(zoom, camX, camY, pixelRatio);
            var multiply = new LooseMesh(zoom, camX, camY, pixelRatio);
            var screen = new LooseMesh(zoom, camX, camY, pixelRatio);
            var lights = heldTarget != null && multiplyTarget != null && screenTarget != null && art.Glow != null;
            var draws = new List<LooseDraw>(8);
            var masks = new List<DirtMask>();
            foreach (var piece in loose)
            {
                var i = piece.Index;
                var mesh = piece.Held ? held : resting;
                if (piece.IsLead)
                {
                    if (lead == null) continue;
                    draws.Clear();
                    LoosePieceDraws.Add(draws, piece, lead.Layouts[i], lead.Centers[i], s, q, art.Lit, camera);
                    foreach (var d in draws)
                    {
                        if (d.Sprite != LooseSprite.LiftShadow) mesh.Quad(d, lead.Slot(i), SourceLead);
                        else if (lead.LiftShadow != null)
                            heldUnder.Quad(d, lead.LiftShadowSlot(i), SourceLeadLiftShadow);
                    }
                    continue;
                }

                var sprite = PieceSpriteLayout.For(glass, pieces[i], q);
                var ps = s * piece.Scale; // D03 · HTML: n = this.s · escalaVis
                draws.Clear();
                LoosePieceDraws.Add(draws, piece, sprite, centers[i], s, q, art.Lit, camera);
                foreach (var d in draws)
                {
                    if (!sheen && d.Sprite == LooseSprite.Specular) continue;
                    switch (d.Sprite)
                    {
                        case LooseSprite.Shadow:
                            mesh.Quad(d, SlotOf(art.ShadowSheet, i, PieceEffect.LooseShadow, sprite, q, s), SourceShadow);
                            break;
                        case LooseSprite.LiftShadow:
                            heldUnder.Quad(d, SlotOf(art.LiftShadowSheet, i, PieceEffect.LiftShadow, sprite, q, s),
                                SourceLiftShadow);
                            break;
                        case LooseSprite.Glow:
                            if (!lights) break;
                            (d.Blend == LooseBlend.Multiply ? multiply : screen).Quad(d,
                                SlotOf(art.GlowSheet, i, PieceEffect.Glow, sprite, q, s), SourceGlow);
                            break;
                        case LooseSprite.Thickness:
                            mesh.Quad(d, SlotOf(art.ThicknessSheet, i, PieceEffect.Thickness, sprite, q, s),
                                SourceThickness);
                            break;
                        case LooseSprite.Relief:
                            mesh.Quad(d, SlotOf(art.ReliefSheet, i, PieceEffect.Relief, sprite, q, s),
                                d.Art == LooseArt.Mixed ? SourceReliefMixed : SourceRelief);
                            break;
                        case LooseSprite.Dirt:
                            masks.Add(piece.Dirt);
                            mesh.Dirt(d, art.Meshes[i], centers[i], ps, art.K, sprite, piece.Dirt, masks.Count - 1,
                                art.Lit);
                            break;
                        default:
                            // Verso, peça lisa, brilho e brilho da peça limpa: os triângulos da peça, lidos da arte no
                            // lugar (p · k).
                            mesh.Piece(d, art.Meshes[i], centers[i], ps, art.K,
                                d.Sprite == LooseSprite.Back ? SourceBack :
                                d.Sprite == LooseSprite.Front && d.Art == LooseArt.Unlit ? SourceFrontUnlit : SourceFront,
                                d.Sprite == LooseSprite.Specular ? ModeSpecular : d.Additive ? ModeAdd : ModeOver);
                            break;
                    }
                }
            }

            var built = resting.Build();
            var builtUnder = heldUnder.Build();
            var builtHeld = held.Build();
            var builtMultiply = multiply.Build();
            var builtScreen = screen.Build();
            var lid = lidOpen < 1;
            Mesh lidQuad = null;
            if (lid)
            {
                var b = new ArtMeshBuilder();
                b.Add(Rect(0, 0, target.width, target.height));
                lidQuad = b.Build("BoxLid");
                var box = GlassBox.Rect;
                _props.Clear();
                _props.SetVector(LidId, new Vector4((float)GlassBox.LidAlpha(lidOpen), (float)GlassBox.LidLift(lidOpen)));
                _props.SetVector(LidCamId, new Vector4((float)zoom, (float)camX, (float)camY, (float)pixelRatio));
                _props.SetVector(BoxRectId, new Vector4((float)box.x, (float)box.y, (float)box.z, (float)box.w));
            }
            var dirtMask = masks.Count > 0 ? DirtMaskTexture(masks) : null;
            var msaa = RenderTexture.GetTemporary(new RenderTextureDescriptor(target.width, target.height,
                GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None) { msaaSamples = _msaa });
            msaa.Create();
            var cmd = new CommandBuffer { name = "LoosePieces " + glass.Id };
            try
            {
                cmd.SetRenderTarget(msaa);
                cmd.ClearRenderTarget(false, true, Color.clear);
                SetCanvasMatrices(cmd, target.width, target.height);
                var sources = new Texture[] { art.Shadow, art.Thickness, art.Relief, art.ReliefMixed ?? art.Relief, art.Back,
                    art.FrontLit };
                for (var i = 0; i < sources.Length; i++)
                {
                    cmd.SetGlobalTexture(SrcIds[i], sources[i]);
                    cmd.SetGlobalVector(SrcSizeIds[i], new Vector4(sources[i].width, sources[i].height));
                }
                cmd.SetGlobalTexture(SrcIds[SourceLiftShadow], art.LiftShadow);
                cmd.SetGlobalVector(SrcSizeIds[SourceLiftShadow],
                    new Vector4(art.LiftShadow.width, art.LiftShadow.height));
                var glow = art.Glow != null ? art.Glow : art.LiftShadow;
                cmd.SetGlobalTexture(SrcIds[SourceGlow], glow);
                var leadShadow = lead?.LiftShadow != null ? lead.LiftShadow : art.LiftShadow;
                cmd.SetGlobalTexture(SrcIds[SourceLeadLiftShadow], leadShadow);
                cmd.SetGlobalVector(SrcSizeIds[SourceLeadLiftShadow], new Vector4(leadShadow.width, leadShadow.height));
                cmd.SetGlobalVector(SrcSizeIds[SourceGlow], new Vector4(glow.width, glow.height));
                BindLeadSource(cmd, lead != null ? lead.Texture : art.FrontLit);
                var unlit = art.FrontUnlit != null ? art.FrontUnlit : art.FrontLit;
                cmd.SetGlobalTexture(SrcIds[SourceFrontUnlit], unlit);
                cmd.SetGlobalVector(SrcSizeIds[SourceFrontUnlit], new Vector4(unlit.width, unlit.height));
                if (dirtMask != null) cmd.SetGlobalTexture(DirtMaskId, dirtMask);
                if (built.vertexCount > 0) cmd.DrawMesh(built, Matrix4x4.identity, _sprites, 0, SpritesPass);
                if (lid) cmd.DrawMesh(lidQuad, Matrix4x4.identity, _sprites, 0, BoxLidPass, _props);
                if (builtUnder.vertexCount > 0) cmd.DrawMesh(builtUnder, Matrix4x4.identity, _sprites, 0, SpritesPass);
                if (heldTarget == null)
                {
                    if (builtHeld.vertexCount > 0)
                        cmd.DrawMesh(builtHeld, Matrix4x4.identity, _sprites, 0, SpritesPass);
                    Resolve(cmd, msaa, target);
                }
                else
                {
                    Resolve(cmd, msaa, target);
                    // D04 · as peças na mão na camada de cima, e a luz colorida delas nas duas do meio.
                    cmd.SetRenderTarget(msaa);
                    cmd.ClearRenderTarget(false, true, Color.clear);
                    if (builtHeld.vertexCount > 0)
                        cmd.DrawMesh(builtHeld, Matrix4x4.identity, _sprites, 0, SpritesPass);
                    Resolve(cmd, msaa, heldTarget);
                    if (multiplyTarget != null)
                    {
                        cmd.SetRenderTarget(multiplyTarget);
                        cmd.ClearRenderTarget(false, true, Color.white);
                        if (builtMultiply.vertexCount > 0)
                            cmd.DrawMesh(builtMultiply, Matrix4x4.identity, _sprites, 0, MultiplyPass);
                    }
                    if (screenTarget != null)
                    {
                        cmd.SetRenderTarget(screenTarget);
                        cmd.ClearRenderTarget(false, true, Color.clear);
                        if (builtScreen.vertexCount > 0)
                            cmd.DrawMesh(builtScreen, Matrix4x4.identity, _sprites, 0, ScreenPass);
                    }
                }
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                DestroyObject(built);
                DestroyObject(builtHeld);
                DestroyObject(builtUnder);
                DestroyObject(builtMultiply);
                DestroyObject(builtScreen);
                if (lidQuad != null) DestroyObject(lidQuad);
                if (dirtMask != null) DestroyObject(dirtMask);
                RenderTexture.ReleaseTemporary(msaa);
            }
        }

        // D03 · as máscaras da sujeira, uma faixa de 32 × 32 por peça (de cima para baixo): r a sujeira (HTML: m), g o
        // úmido e b o brilho da célula limpa, como o _mascara as faz (alfa = round(clamp(v · t / 255) · 255)).
        private static Texture2D DirtMaskTexture(IReadOnlyList<DirtMask> masks)
        {
            const int side = DirtMask.Side;
            var h = side * masks.Count;
            var tex = new Texture2D(side, h, TextureFormat.RGBA32, false, true)
            {
                name = "DirtMasks",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var px = new Color32[side * h];
            for (var m = 0; m < masks.Count; m++)
            {
                var mask = masks[m];
                for (var c = 0; c < DirtMask.Cells; c++)
                {
                    int x = c % side, y = m * side + c / side;
                    // A linha 0 da textura fica embaixo: as faixas vão de cabeça para baixo, como as outras fontes.
                    px[(h - 1 - y) * side + x] = new Color32(mask.Dirt[c], MaskByte(mask.Wet[c]),
                        MaskByte(mask.Live[c]), 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static byte MaskByte(float v) => (byte)math.floor(math.clamp(v, 0, 1) * 255 + .5);

        // O canvas do efeito da peça i na folha: x, y, largura e altura em px.
        private static double4 SlotOf(PieceSpriteSheet sheet, int i, PieceEffect effect, PieceSpriteLayout sprite,
            double quality, double boardScale)
        {
            var e = PieceEffectLayout.For(effect, sprite.PixelWidth, sprite.PixelHeight, quality,
                PieceEffectLayout.ReliefScale(sprite, boardScale));
            return new double4(sheet.Slots[i].x, sheet.Slots[i].y, e.Width, e.Height);
        }

        // HTML: ftq_mix, a apagada e por cima a acesa com ,4; alfa reto, com mipmaps como as outras artes.
        private RenderTexture RenderMix(RenderTexture lit, RenderTexture unlit)
        {
            int w = lit.width, h = lit.height;
            var output = NewOutput(w, h, "LooseMix");
            var b = new ArtMeshBuilder();
            var quad = b.Add(Rect(0, 0, w, h));
            var meshes = b.Build("LooseMix");
            var cmd = new CommandBuffer { name = "LooseMix" };
            try
            {
                cmd.SetRenderTarget(output);
                SetCanvasMatrices(cmd, w, h);
                cmd.SetGlobalTexture(MixLitId, lit);
                cmd.SetGlobalTexture(MixUnlitId, unlit);
                cmd.SetGlobalVector(SrcSizeIds[0], new Vector4(w, h));
                _props.Clear();
                _props.SetFloat("_LitFloor", (float)LoosePieceDraws.LitFloor);
                cmd.DrawMesh(meshes, Matrix4x4.identity, _sprites, quad, MixPass, _props);
                cmd.GenerateMips(output);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                DestroyObject(meshes);
            }
            return output;
        }

        // A malha da camada: cada passo já transformado como o canvas (translate, rotate, scale) e levado à tela.
        private sealed class LooseMesh
        {
            private readonly double _zoom, _pxr;
            private readonly double2 _cam;
            private readonly List<Vector3> _pos = new List<Vector3>();
            private readonly List<Vector4> _uv = new List<Vector4>();
            private readonly List<Vector4> _draw = new List<Vector4>();
            private readonly List<Vector4> _gradient = new List<Vector4>();
            private readonly List<int> _tris = new List<int>();

            public LooseMesh(double zoom, double camX, double camY, double pixelRatio)
            {
                _zoom = zoom;
                _cam = new double2(camX, camY);
                _pxr = pixelRatio;
            }

            // Um ponto local da peça (px da mesa, em volta do centro) na tela da camada.
            private Vector3 ToScreen(LooseDraw d, double2 local)
            {
                if (d.Mirrored) local.x = -local.x;
                local *= d.Stretch; // D04 · o aperto da peça recém-pega (HTML: scale(1 + _ftqSq, 1 − _ftqSq))
                local *= d.Scale; // D04 · a peça erguida cresce em volta da posição (HTML: scale(1 + ,06K))
                double c = math.cos(d.Angle), sn = math.sin(d.Angle);
                var world = d.Position + new double2(local.x * c - local.y * sn, local.x * sn + local.y * c);
                var screen = (world * _zoom + _cam) * _pxr;
                return new Vector3((float)screen.x, (float)screen.y, 0);
            }

            // O canvas do efeito (slot da folha) esticado na caixa do passo.
            public void Quad(LooseDraw d, double4 slot, int source)
            {
                var r = d.Rect;
                var start = _pos.Count;
                for (var j = 0; j < 4; j++)
                {
                    var f = new double2(j == 1 || j == 2 ? 1 : 0, j >= 2 ? 1 : 0);
                    _pos.Add(ToScreen(d, r.xy + f * r.zw));
                    var src = slot.xy + f * slot.zw;
                    _uv.Add(new Vector4((float)src.x, (float)src.y, 0, 0));
                    _draw.Add(new Vector4(source, (float)d.Alpha, d.Additive ? ModeAdd : ModeOver, 0));
                    _gradient.Add(Vector4.zero);
                }
                _tris.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            // Os triângulos da peça (px do desenho), com a fonte em p · k; no brilho, o px no sprite do brilho.
            public void Piece(LooseDraw d, TriangleMesh piece, double2 center, double boardScale, double k, int source,
                int mode)
            {
                var start = _pos.Count;
                var band = d.Band;
                var r = d.Rect;
                var spriteScale = d.Additive
                    ? new double2(band.SpriteWidth / r.z, band.SpriteHeight / r.w)
                    : double2.zero;
                foreach (var p in piece.Vertices)
                {
                    var local = (p - center) * boardScale;
                    _pos.Add(ToScreen(d, local));
                    var sp = (local - r.xy) * spriteScale;
                    _uv.Add(new Vector4((float)(p.x * k), (float)(p.y * k), (float)sp.x, (float)sp.y));
                    _draw.Add(new Vector4(source, (float)d.Alpha, mode, 0));
                    _gradient.Add(new Vector4((float)band.Start.x, (float)band.Start.y, (float)band.End.x,
                        (float)band.End.y));
                }
                foreach (var t in piece.Triangles) _tris.Add(start + t);
            }

            // D03 · a sujeira (HTML: e0.desenharOverlay) nos triângulos da peça: uv.xy o px da arte no lugar (p · k),
            // uv.zw o px no sprite da peça; a faixa da máscara, o tamanho do sprite, a escala da textura
            // (max(,6, k · ,9)), o tipo e o que desenhar (1 a apagada por baixo, 2 o úmido, 4 o brilho).
            public void Dirt(LooseDraw d, TriangleMesh piece, double2 center, double boardScale, double k,
                PieceSpriteLayout sprite, DirtMask mask, int slot, bool lit)
            {
                var start = _pos.Count;
                var origin = new double2(sprite.X, sprite.Y);
                var flags = (lit ? 1 : 0) | (Any(mask.Wet) ? 2 : 0) | (Any(mask.Live) ? 4 : 0);
                var kind = System.Array.IndexOf(DirtKindOrder, mask.Kind) + 8 * flags;
                var scale = math.max(.6, sprite.K * .9);
                foreach (var p in piece.Vertices)
                {
                    _pos.Add(ToScreen(d, (p - center) * boardScale));
                    var sp = (p - origin) * sprite.K;
                    _uv.Add(new Vector4((float)(p.x * k), (float)(p.y * k), (float)sp.x, (float)sp.y));
                    _draw.Add(new Vector4(SourceFront, (float)d.Alpha, ModeDirt, slot));
                    _gradient.Add(new Vector4(sprite.PixelWidth, sprite.PixelHeight, (float)scale, kind));
                }
                foreach (var t in piece.Triangles) _tris.Add(start + t);
            }

            // HTML: desenharOverlay, o úmido e o brilho só entram com alguma célula acima de ,01.
            private static bool Any(IReadOnlyList<float> cells)
            {
                for (var c = 0; c < cells.Count; c++)
                    if (cells[c] > .01f) return true;
                return false;
            }

            public Mesh Build()
            {
                var mesh = new Mesh { name = "LoosePieces", indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(_pos);
                mesh.SetUVs(0, _uv);
                mesh.SetUVs(1, _draw);
                mesh.SetUVs(2, _gradient);
                mesh.SetTriangles(_tris, 0, false);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
                return mesh;
            }
        }
    }
}
