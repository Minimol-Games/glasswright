using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C12 · a cor do selo de um cliente atendido, na etiqueta e na cabeça do alfinete: o ponto mais colorido da arte do
    /// vitral reduzida a 8 × 8. HTML: NV.selo.
    /// </summary>
    public static class WindowSeal
    {
        public const int SampleSize = 8;

        // HTML: "#b0793a", quando a arte não tem cor.
        private static readonly int3 NoColour = new int3(0xb0, 0x79, 0x3a);

        /// <summary>A cor, de 0 a 255 por canal.</summary>
        /// <param name="pixels">Os pontos (r, g, b, a), da linha de cima para a de baixo; no empate vale o primeiro.</param>
        public static int3 Colour(IReadOnlyList<int4> pixels)
        {
            var best = 0.0;
            var colour = NoColour;
            foreach (var p in pixels)
            {
                var strength = (math.cmax(p.xyz) - math.cmin(p.xyz)) * (p.w / 255.0);
                if (strength <= best) continue;
                best = strength;
                colour = p.xyz;
            }
            return colour;
        }
    }
}
