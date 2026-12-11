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
        /// D08 · o contorno das peças de vidro que acompanha a referência no tabuleiro, no chumbo e na estrutura
        /// (HTML: pathGabarito, 2 px), na grade das camadas (J com <see cref="LayerPad"/> de cada lado, em
        /// min(<paramref name="quality"/>, 3) px por px da mesa): R = cobertura do traço (cada pixel uma vez, como o
        /// stroke de um Path2D só); a cor sai do shader da mesa. Quem chama é dono da textura.
        /// </summary>
        public RenderTexture RenderTemplateMask(StainedGlass glass, IReadOnlyList<CutPiece> pieces, double quality)
        {
            RequireMask();
            var lq = math.min(quality, MaxLayerQuality);
            var board = TableLayout.Board;
            int size = math.max(1, (int)math.floor((board.z + LayerPad * 2) * lq));
            var fit = TableBoardFit.For(glass);
            var shift = (fit.Origin - (board.xy - LayerPad)) * lq;
            var outlines = pieces.SelectMany(p => p.Polygons)
                .Select(poly => poly.Select(q => q * fit.Scale * lq + shift).ToArray()).ToList();

            var b = new ArtMeshBuilder();
            var width = TableReference.TemplateWidth * lq;
            var stroke = b.Add(StrokeGeometry.Capsules(outlines, true, width,
                StrokeGeometry.SegmentsFor(width / 2, _maxChordError)));
            var meshes = b.Build("TemplateMask");

            var output = NewOutput(size, size, $"TemplateMask_{glass.Id}");
            var target = RenderTexture.GetTemporary(new RenderTextureDescriptor(size, size,
                GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None) { msaaSamples = _msaa });
            target.Create();
            var cmd = new CommandBuffer { name = "TemplateMask " + glass.Id };
            try
            {
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(false, true, Color.clear);
                SetCanvasMatrices(cmd, size, size);
                if (!b.IsEmpty(stroke)) Coverage(cmd, meshes, stroke, MaskCoverageR);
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
        /// D08 · o desenho do vitral para o cartão da referência (HTML: C5, j1(t, Z·A, mesa.luz)), em escala
        /// <paramref name="k"/>, numa textura sRGB com os mesmos bytes da arte: a UI a lê como cor de verdade. Quem
        /// chama é dono da textura.
        /// </summary>
        public RenderTexture RenderReferenceThumb(StainedGlass glass, double k, bool lit)
        {
            var art = Render(glass, ClampScale(glass, k), lit);
            try
            {
                var thumb = new RenderTexture(art.width, art.height, GraphicsFormat.R8G8B8A8_SRGB, GraphicsFormat.None)
                {
                    name = $"ReferenceThumb_{glass.Id}",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                };
                thumb.Create();
                // Os bytes sRGB do canvas passam como estão; a textura sRGB os devolve como cor linear.
                Graphics.CopyTexture(art, 0, 0, thumb, 0, 0);
                return thumb;
            }
            finally
            {
                DestroyObject(art);
            }
        }
    }
}
