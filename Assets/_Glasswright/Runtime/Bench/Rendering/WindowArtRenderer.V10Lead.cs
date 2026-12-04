using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Glasswright.Bench.Rendering
{
    public sealed partial class WindowArtRenderer
    {
        /// <summary>
        /// D13 · o chumbo das peças encaixadas no corte de chumbo dos desenhos da v10 (HTML: gw10_chumbo, gw10_traco no
        /// pathAlvo de cada encaixada) na grade das camadas (J com <see cref="LayerPad"/> de cada lado, em
        /// min(<paramref name="quality"/>, 3) px por px da mesa): R = o traço escuro, G = a alma e B = o brilho deslocado.
        /// Cada canal é cobertura (o traço pinta cada pixel uma vez, como o stroke de um Path2D só); as cores saem do
        /// shader da mesa. Quem chama é dono da textura.
        /// </summary>
        public RenderTexture RenderV10LeadMask(StainedGlass glass, IReadOnlyList<CutPiece> pieces,
            IEnumerable<int> placed, double quality)
        {
            var polys = placed.Where(i => i >= 0 && i < pieces.Count).SelectMany(i => pieces[i].Polygons).ToList();
            return StrokeMask(glass, polys, V10Lead.PieceOuter, V10Lead.PieceCore, V10Lead.PieceHighlight,
                V10Lead.PieceHighlightOffset, quality, "V10Lead");
        }

        /// <summary>
        /// D13 · o perfil em U da moldura na silhueta (HTML: gw10_chumbo, stroke(silPath)) na grade das camadas: R = o
        /// traço escuro, G = a alma e B = o brilho, como coberturas. Quem chama é dono da textura.
        /// </summary>
        public RenderTexture RenderV10FrameMask(StainedGlass glass, double quality) =>
            StrokeMask(glass, new[] { glass.Silhouette }, V10Lead.FrameOuter, V10Lead.FrameCore,
                V10Lead.FrameHighlight, 0, quality, "V10Frame");

        // Três traços dos mesmos caminhos (em px do desenho), com juntas e pontas redondas: larguras em múltiplos de
        // g = largura_chumbo·s; o brilho com no mínimo ,6 px da mesa e deslocado −offset·g em x e y.
        private RenderTexture StrokeMask(StainedGlass glass, IReadOnlyList<double2[]> polys, double outer, double core,
            double highlight, double offset, double quality, string name)
        {
            RequireMask();
            var lq = math.min(quality, MaxLayerQuality);
            var board = TableLayout.Board;
            int size = math.max(1, (int)math.floor((board.z + LayerPad * 2) * lq));
            var fit = TableBoardFit.For(glass);
            var shift = (fit.Origin - (board.xy - LayerPad)) * lq;
            var g = V10Lead.Width(glass, fit.Scale);
            double2 ToLayer(double2 p) => p * fit.Scale * lq + shift;
            var paths = polys.Select(poly => poly.Select(ToLayer).ToArray()).ToList();
            var moved = paths.Select(poly => poly.Select(p => p - offset * g * lq).ToArray()).ToList();

            var b = new ArtMeshBuilder();
            int Stroke(IReadOnlyList<double2[]> lines, double width) => b.Add(StrokeGeometry.Capsules(lines, true,
                width, StrokeGeometry.SegmentsFor(width / 2, _maxChordError)));
            var outerMesh = Stroke(paths, g * outer * lq);
            var coreMesh = Stroke(paths, g * core * lq);
            var highlightMesh = Stroke(moved, V10Lead.Highlight(g, highlight) * lq);
            var meshes = b.Build(name);

            var output = NewOutput(size, size, $"{name}_{glass.Id}");
            var target = RenderTexture.GetTemporary(new RenderTextureDescriptor(size, size,
                GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None) { msaaSamples = _msaa });
            target.Create();
            var cmd = new CommandBuffer { name = name + " " + glass.Id };
            try
            {
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(false, true, Color.clear);
                SetCanvasMatrices(cmd, size, size);
                if (!b.IsEmpty(outerMesh)) Coverage(cmd, meshes, outerMesh, MaskCoverageR);
                if (!b.IsEmpty(coreMesh)) Coverage(cmd, meshes, coreMesh, MaskCoverageG);
                if (!b.IsEmpty(highlightMesh)) Coverage(cmd, meshes, highlightMesh, MaskCoverageB);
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
    }
}
