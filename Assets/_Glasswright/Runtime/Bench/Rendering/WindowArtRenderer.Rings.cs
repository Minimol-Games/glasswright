using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench;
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
    public sealed partial class WindowArtRenderer
    {
        /// <summary>
        /// D13 · os anéis do corte radial na grade das camadas (J com <see cref="LayerPad"/> de cada lado, em
        /// min(<paramref name="quality"/>, 3) px por px da mesa), com o anel <paramref name="activeRing"/> ativo: R = o
        /// contorno das peças dos outros anéis (HTML: _desenharFundo, 1 px), G = o preenchimento das peças do anel ativo e
        /// B = o contorno delas (HTML: desenhar, pathAneis[anelAtivo], 2,5 px). Cada canal é cobertura (o traço pinta cada
        /// pixel uma vez, como o stroke de um Path2D só); as cores e o pulso saem do shader da mesa. Quem chama é dono da
        /// textura.
        /// </summary>
        public RenderTexture RenderRingMask(StainedGlass glass, IReadOnlyList<CutPiece> pieces, int activeRing,
            double quality)
        {
            RequireMask();
            var lq = math.min(quality, MaxLayerQuality);
            var board = TableLayout.Board;
            int size = math.max(1, (int)math.floor((board.z + LayerPad * 2) * lq));
            var fit = TableBoardFit.For(glass);
            var shift = (fit.Origin - (board.xy - LayerPad)) * lq;
            double2 ToLayer(double2 p) => p * fit.Scale * lq + shift;

            var outlines = new List<double2[]>();
            var active = new List<double2[]>();
            var activePieces = new List<double2[][]>();
            foreach (var piece in pieces)
            {
                var polys = piece.Polygons.Select(poly => poly.Select(ToLayer).ToArray()).ToArray();
                if (piece.Ring != activeRing)
                {
                    outlines.AddRange(polys);
                    continue;
                }
                active.AddRange(polys);
                activePieces.Add(polys);
            }

            var b = new ArtMeshBuilder();
            double outline = RadialRings.OutlineWidth * lq, stroke = RadialRings.ActiveWidth * lq;
            var outlineMesh = b.Add(StrokeGeometry.Capsules(outlines, true, outline,
                StrokeGeometry.SegmentsFor(outline / 2, _maxChordError)));
            var fills = activePieces.Select(polys => b.Add(Triangulator.Triangulate(polys))).ToList();
            var strokeMesh = b.Add(StrokeGeometry.Capsules(active, true, stroke,
                StrokeGeometry.SegmentsFor(stroke / 2, _maxChordError)));
            var meshes = b.Build("RingMask");

            var output = NewOutput(size, size, $"RingMask_{glass.Id}_{activeRing}");
            var target = RenderTexture.GetTemporary(new RenderTextureDescriptor(size, size,
                GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None) { msaaSamples = _msaa });
            target.Create();
            var cmd = new CommandBuffer { name = "RingMask " + glass.Id };
            try
            {
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(false, true, Color.clear);
                SetCanvasMatrices(cmd, size, size);
                if (!b.IsEmpty(outlineMesh)) Coverage(cmd, meshes, outlineMesh, MaskCoverageR);
                foreach (var fill in fills)
                    if (!b.IsEmpty(fill)) Coverage(cmd, meshes, fill, MaskCoverageG);
                if (!b.IsEmpty(strokeMesh)) Coverage(cmd, meshes, strokeMesh, MaskCoverageB);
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
