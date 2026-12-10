using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cutting
{
    /// <summary>
    /// D02 · o molde de uma peça de vidro na mesa de corte: a peça, a família, a área e a caixa bruta no desenho (HTML:
    /// p, fam, area, bbBruto).
    /// </summary>
    public readonly struct CutPattern
    {
        public CutPattern(int piece, Cuts.ColorFamily family, double area, double4 bounds)
        {
            Piece = piece;
            Family = family;
            Area = area;
            Bounds = bounds;
        }

        /// <summary>O índice da peça na mesa.</summary>
        public int Piece { get; }

        public Cuts.ColorFamily Family { get; }

        /// <summary>Área do vidro, em px² do desenho (HTML: area).</summary>
        public double Area { get; }

        /// <summary>A caixa bruta: x, y, largura, altura em px do desenho (HTML: bbBruto).</summary>
        public double4 Bounds { get; }
    }
}
