using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Characters
{
    /// <summary>
    /// F01 · a cor que o vitral instalado joga aos pés do cliente: a média dos pontos coloridos da arte, pesada pela
    /// saturação. HTML: GWBinst.cor e GWRET.tinge.
    /// </summary>
    public static class WindowLight
    {
        /// <summary>A arte é lida reduzida a este tamanho (HTML: canvas de 24×32).</summary>
        public const int SampleWidth = 24;

        public const int SampleHeight = 32;

        /// <summary>A força da mancha no chão (HTML: min(0,75; 0,25 × 2,2)).</summary>
        public const double Strength = 0.55;

        // HTML: mx > 60 e W < 0,5.
        private const int DarkestCounted = 60;
        private const double LeastColour = 0.5;

        /// <summary>A cor, de 0 a 255 por canal, ou null se a arte quase não tem cor.</summary>
        public static int3? Dominant(IReadOnlyList<int3> pixels)
        {
            var sum = double3.zero;
            double weight = 0;
            foreach (var p in pixels)
            {
                var max = math.cmax(p);
                if (max <= DarkestCounted) continue;
                var w = (max - math.cmin(p)) / 255.0;
                sum += (double3)p * w;
                weight += w;
            }
            if (weight < LeastColour) return null;
            return (int3)math.floor(sum / weight + 0.5);
        }
    }
}
