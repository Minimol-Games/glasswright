using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// Desenho de um vitral (HTML: bancada Z2[id]): tamanho em px do desenho, silhueta e regiões de cor.
    /// Os dados vêm já preparados pelo HTML (regiões grandes divididas, r5), como foram extraídos.
    /// </summary>
    public sealed class StainedGlass
    {
        public StainedGlass(string id, string shape, double width, double height, double2[] silhouette,
            IReadOnlyList<StainedGlassRegion> regions, bool onePiecePerRegion = false,
            IReadOnlyList<PaintStroke> paint = null, double leadWidth = 0)
        {
            LeadWidth = leadWidth;
            Paint = paint ?? System.Array.Empty<PaintStroke>();
            OnePiecePerRegion = onePiecePerRegion;
            Id = id;
            Shape = shape;
            Width = width;
            Height = height;
            Silhouette = silhouette;
            Regions = regions;
            SilhouetteSign = math.sign(Polygons.SignedArea(silhouette));
            if (SilhouetteSign == 0) SilhouetteSign = 1;
            SilhouetteArea = math.abs(Polygons.SignedArea(silhouette));
        }

        /// <summary>Id do HTML: V01–V10, B01, B02.</summary>
        public string Id { get; }

        /// <summary>Forma da janela (HTML: forma): retangular, arco, oculo, meia_lua…</summary>
        public string Shape { get; }

        public double Width { get; }
        public double Height { get; }
        public double2[] Silhouette { get; }

        /// <summary>
        /// Desenho da v10 com uma peça por região no corte de chumbo, sem juntar regiões (HTML: v10.fixo).
        /// </summary>
        public bool OnePiecePerRegion { get; }
        public IReadOnlyList<StainedGlassRegion> Regions { get; }

        /// <summary>Largura do chumbo em px do desenho (HTML: largura_chumbo).</summary>
        public double LeadWidth { get; }

        /// <summary>Traços de pintura (grisalha) sobre o vidro (HTML: pintura).</summary>
        public IReadOnlyList<PaintStroke> Paint { get; }

        /// <summary>Sentido da silhueta, 1 ou −1 (HTML: V6().sgn).</summary>
        public double SilhouetteSign { get; }

        /// <summary>Área da silhueta em px² (HTML: V6().area).</summary>
        public double SilhouetteArea { get; }
    }
}
