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
    // D13 · o que a mesa desenha do vitral fora dos sprites: a silhueta no tabuleiro e as camadas das peças
    // encaixadas (HTML: _desenharTabuleiro, _sombrasTabuleiro e _atualizarCamadas). Quem compõe é o shader
    // TableSurface, nos bytes sRGB.
    public sealed partial class WindowArtRenderer
    {
        /// <summary>Margem do canvas do tabuleiro em volta de J, em px da mesa (HTML: _desenharTabuleiro, r = 150).</summary>
        public const double BoardMargin = 150;

        /// <summary>Folga das camadas das peças em volta de J, em px da mesa (HTML: _camadas.pad = 40).</summary>
        public const double LayerPad = 40;

        /// <summary>Escala do canvas do halo e a folga dele em volta de J (HTML: _sombrasTabuleiro, o = .35, t = 40).</summary>
        public const double HaloScale = .35, HaloPad = 40;

        /// <summary>Qualidade máxima das camadas das peças (HTML: _atualizarCamadas, min(q, 3)).</summary>
        public const double MaxLayerQuality = 3;

        // Passes do TableMask (ordem no .shader).
        private const int MaskCoverageR = 0, MaskCoverageG = 1, MaskCoverageAll = 2, MaskBlur = 3, MaskBlurG = 4,
            MaskCoverageB = 5;

        // HTML: _desenharTabuleiro, setLineDash([12, 7]) e lineWidth 1.6; _sombrasTabuleiro, shadowBlur 40 · o.
        private const double DashOn = 12, DashOff = 7, SilhouetteStroke = 1.6, HaloBlur = 40 * HaloScale;

        // HTML: _atualizarCamadas, o fio de luz em volta de cada peça encaixada (largura, cor), do largo ao fino.
        private static readonly (double width, Vector4 color)[] GlowStrokes =
        {
            (13, Rgba(255, 190, 90, .30)),
            (7, Rgba(255, 222, 150, .62)),
            (3.2, Rgba(255, 246, 222, .95)),
            (1.4, Rgba(255, 255, 250, 1)),
        };

        private static readonly int MaskSourceId = Shader.PropertyToID("_MaskSource");
        private static readonly int MaskSourceSizeId = Shader.PropertyToID("_MaskSourceSize");

        /// <summary>
        /// A silhueta do vitral no canvas do tabuleiro (J com <see cref="BoardMargin"/> de cada lado, em
        /// <paramref name="quality"/> px por px da mesa, como as texturas Board_*): R = cobertura do preenchimento,
        /// G = cobertura do traço tracejado. As cores saem da luz da mesa no shader. Quem chama é dono da textura.
        /// </summary>
        public RenderTexture RenderSilhouetteMask(StainedGlass glass, double quality)
        {
            RequireMask();
            var board = TableLayout.Board;
            var origin = board.xy - BoardMargin;
            int size = math.max(1, (int)math.floor((board.z + BoardMargin * 2) * quality));
            var fit = TableBoardFit.For(glass);
            var table = glass.Silhouette.Select(fit.ToTable).ToArray();
            double2 ToCanvas(double2 p) => (p - origin) * quality;

            var b = new ArtMeshBuilder();
            var fill = b.Add(Triangulator.Triangulate(new[] { table.Select(ToCanvas).ToArray() }));
            var width = SilhouetteStroke * quality;
            var dashes = StrokeGeometry.Dashes(table, true, DashOn, DashOff)
                .Select(d => d.Select(ToCanvas).ToArray()).ToList();
            var stroke = b.Add(StrokeGeometry.Polylines(dashes, width,
                StrokeGeometry.SegmentsFor(width / 2, _maxChordError)));
            var meshes = b.Build("SilhouetteMask");

            var output = NewOutput(size, size, $"SilhouetteMask_{glass.Id}");
            var target = RenderTexture.GetTemporary(new RenderTextureDescriptor(size, size,
                GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None) { msaaSamples = _msaa });
            target.Create();
            var cmd = new CommandBuffer { name = "SilhouetteMask " + glass.Id };
            try
            {
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(false, true, Color.clear);
                SetCanvasMatrices(cmd, size, size);
                Coverage(cmd, meshes, fill, MaskCoverageR);
                Coverage(cmd, meshes, stroke, MaskCoverageG);
                Resolve(cmd, target, output);
                cmd.GenerateMips(output);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                DestroyObject(meshes);
                RenderTexture.ReleaseTemporary(target);
            }
            return output;
        }

        /// <summary>
        /// O halo da silhueta (HTML: _sombrasTabuleiro, halo): J com <see cref="HaloPad"/> de cada lado, a
        /// <see cref="HaloScale"/> px por px da mesa. R = cobertura da silhueta, G = a mesma desfocada pelo
        /// shadowBlur (σ = 7 px). A cor do halo e da sombra sai no shader. Quem chama é dono da textura.
        /// </summary>
        public RenderTexture RenderSilhouetteHalo(StainedGlass glass)
        {
            RequireMask();
            var board = TableLayout.Board;
            var origin = board.xy - HaloPad;
            int size = math.max(1, (int)math.floor((board.z + HaloPad * 2) * HaloScale));
            var fit = TableBoardFit.For(glass);
            var b = new ArtMeshBuilder();
            var fill = b.Add(Triangulator.Triangulate(new[]
                { glass.Silhouette.Select(p => (fit.ToTable(p) - origin) * HaloScale).ToArray() }));
            var quad = b.Add(Rect(0, 0, size, size));
            var meshes = b.Build("SilhouetteHalo");

            var output = NewOutput(size, size, $"SilhouetteHalo_{glass.Id}");
            var plain = new RenderTextureDescriptor(size, size, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None);
            var target = RenderTexture.GetTemporary(new RenderTextureDescriptor(size, size,
                GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None) { msaaSamples = _msaa });
            var a = RenderTexture.GetTemporary(plain);
            var h = RenderTexture.GetTemporary(plain);
            foreach (var t in new[] { target, a, h }) t.Create();
            var cmd = new CommandBuffer { name = "SilhouetteHalo " + glass.Id };
            try
            {
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(false, true, Color.clear);
                SetCanvasMatrices(cmd, size, size);
                Coverage(cmd, meshes, fill, MaskCoverageAll);
                Resolve(cmd, target, a);
                cmd.CopyTexture(a, 0, 0, output, 0, 0);

                // shadowBlur = 2σ: a → h na horizontal, h → G da saída na vertical.
                MaskBlurPass(cmd, meshes, quad, a, h, size, Vector2.right, MaskBlur);
                MaskBlurPass(cmd, meshes, quad, h, output, size, Vector2.up, MaskBlurG);
                cmd.GenerateMips(output);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                DestroyObject(meshes);
                RenderTexture.ReleaseTemporary(target);
                RenderTexture.ReleaseTemporary(a);
                RenderTexture.ReleaseTemporary(h);
            }
            return output;
        }

        /// <summary>
        /// As camadas das peças encaixadas (HTML: _atualizarCamadas), J com <see cref="LayerPad"/> de cada lado em
        /// min(<paramref name="quality"/>, 3) px por px da mesa: a camada do vidro (devolvida, alfa reto como as
        /// outras texturas da arte), com o recorte de cada peça tirado da arte das peças (<paramref name="front"/>, de
        /// <see cref="RenderPieces"/> na mesma <paramref name="quality"/>), e o fio de luz (<paramref name="glow"/>,
        /// cor pré-multiplicada), os quatro traços redondos em volta de cada peça, na ordem em que encaixaram, já
        /// recortado pela silhueta (o HTML recorta ao desenhar a camada). Quem chama é dono das texturas.
        /// </summary>
        public RenderTexture RenderPlacedLayers(RenderTexture front, StainedGlass glass, IReadOnlyList<CutPiece> pieces,
            IReadOnlyList<int> placed, double quality, out RenderTexture glow)
        {
            if (_effect == null) throw new InvalidOperationException("WindowArtStyle sem o shader dos efeitos.");
            var lq = math.min(quality, MaxLayerQuality);
            var board = TableLayout.Board;
            int size = math.max(1, (int)math.floor((board.z + LayerPad * 2) * lq));
            var fit = TableBoardFit.For(glass);
            var k = ClampScale(glass, fit.Scale * quality);
            // Do desenho para a camada: ponto · s · lq + (origem − (J − pad)) · lq.
            var shift = (fit.Origin - (board.xy - LayerPad)) * lq;
            double2 ToLayer(double2 p) => p * fit.Scale * lq + shift;
            var map = new Vector4((float)(fit.Scale * lq / k), (float)(fit.Scale * lq / k), (float)shift.x,
                (float)shift.y);

            var b = new ArtMeshBuilder();
            var silhouette = b.Add(Triangulator.Triangulate(new[] { glass.Silhouette.Select(ToLayer).ToArray() }));
            var quad = b.Add(Rect(0, 0, size, size));
            var clips = new List<int>();
            var strokes = new List<int[]>();
            foreach (var i in placed)
            {
                var polys = pieces[i].Polygons.Select(poly => poly.Select(ToLayer).ToArray()).ToArray();
                clips.Add(b.Add(Triangulator.Triangulate(polys)));
                strokes.Add(GlowStrokes.Select(s => b.Add(StrokeGeometry.Capsules(polys, true, s.width * lq,
                    StrokeGeometry.SegmentsFor(s.width * lq / 2, _maxChordError)))).ToArray());
            }
            var meshes = b.Build("PlacedLayers");

            var output = NewOutput(size, size, $"PlacedGlass_{glass.Id}");
            glow = NewOutput(size, size, $"PlacedGlow_{glass.Id}");
            var copy = RenderTexture.GetTemporary(new RenderTextureDescriptor(size, size,
                GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None) { msaaSamples = _msaa });
            var strokeTarget = RenderTexture.GetTemporary(new RenderTextureDescriptor(size, size,
                GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.D24_UNorm_S8_UInt) { msaaSamples = _msaa });
            var a = RenderTexture.GetTemporary(new RenderTextureDescriptor(size, size, GraphicsFormat.R8G8B8A8_UNorm,
                GraphicsFormat.None));
            foreach (var t in new[] { copy, strokeTarget, a }) t.Create();
            var cmd = new CommandBuffer { name = "PlacedLayers " + glass.Id };
            try
            {
                // Vidro: o recorte de cada peça encaixada, da arte das peças, sem pré-multiplicar no fim.
                cmd.SetRenderTarget(copy);
                cmd.ClearRenderTarget(false, true, Color.clear);
                SetCanvasMatrices(cmd, size, size);
                SetEffectSource(cmd, front);
                foreach (var clip in clips)
                {
                    if (b.IsEmpty(clip)) continue;
                    _props.Clear();
                    _props.SetVector(MapId, map);
                    cmd.DrawMesh(meshes, Matrix4x4.identity, _effect, clip, EffectCopy, _props);
                }
                Resolve(cmd, copy, a);
                cmd.SetRenderTarget(output);
                SetCanvasMatrices(cmd, size, size);
                SetEffectSource(cmd, a);
                cmd.DrawMesh(meshes, Matrix4x4.identity, _effect, quad, EffectUnpremultiply);
                cmd.GenerateMips(output);

                // Fio: a silhueta liga o stencil (transparente) e cada traço pinta uma vez só dentro dela.
                cmd.SetRenderTarget(strokeTarget);
                cmd.ClearRenderTarget(true, true, Color.clear);
                SetCanvasMatrices(cmd, size, size);
                Solid(cmd, meshes, silhouette, SilhouetteFill, Vector4.zero);
                foreach (var piece in strokes)
                    for (var j = 0; j < GlowStrokes.Length; j++)
                        if (!b.IsEmpty(piece[j]))
                            Stroke(cmd, meshes, piece[j], SilhouetteOnce, GlowStrokes[j].color);
                Resolve(cmd, strokeTarget, glow);
                cmd.GenerateMips(glow);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                DestroyObject(meshes);
                RenderTexture.ReleaseTemporary(copy);
                RenderTexture.ReleaseTemporary(strokeTarget);
                RenderTexture.ReleaseTemporary(a);
            }
            return output;
        }

        private void RequireMask()
        {
            if (_mask == null) throw new InvalidOperationException("WindowArtStyle sem o shader das máscaras da mesa.");
        }

        private void Coverage(CommandBuffer cmd, Mesh meshes, int subMesh, int pass) =>
            cmd.DrawMesh(meshes, Matrix4x4.identity, _mask, subMesh, pass);

        private void MaskBlurPass(CommandBuffer cmd, Mesh meshes, int quad, RenderTexture from, RenderTexture to,
            int size, Vector2 direction, int pass)
        {
            cmd.SetRenderTarget(to);
            SetCanvasMatrices(cmd, size, size);
            cmd.SetGlobalTexture(MaskSourceId, from);
            cmd.SetGlobalVector(MaskSourceSizeId, new Vector4(from.width, from.height));
            _props.Clear();
            _props.SetFloat(SigmaId, (float)(HaloBlur / 2));
            _props.SetVector(DirectionId, direction);
            cmd.DrawMesh(meshes, Matrix4x4.identity, _mask, quad, pass, _props);
        }
    }
}
