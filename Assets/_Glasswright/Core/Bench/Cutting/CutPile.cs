using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cutting
{
    /// <summary>
    /// D02 · o monte de uma cor depois do corte: o lado da mesa (0 esquerda, 1 direita), a faixa na tela de 1920 × 1080
    /// (x0, y0, x1, y1) e a semente da arrumação (HTML: gw10_montes, C2(4242 + i·977 + k·31)).
    /// </summary>
    public readonly struct CutPile
    {
        public CutPile(ColorFamily family, int side, double4 rect, uint seed)
        {
            Family = family;
            Side = side;
            Rect = rect;
            Seed = seed;
        }

        public ColorFamily Family { get; }

        public int Side { get; }

        /// <summary>A faixa na tela lógica: x0, y0, x1, y1.</summary>
        public double4 Rect { get; }

        public uint Seed { get; }
    }
}
