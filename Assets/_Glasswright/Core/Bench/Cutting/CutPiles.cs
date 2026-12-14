using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cutting
{
    /// <summary>
    /// D02 · as peças cortadas chegam à bancada em montes por cor, nas laterais da mesa (HTML: gw10_montes). Há duas
    /// áreas livres na tela: a esquerda, abaixo do bilhete, e a direita, acima do desenho de referência. As cores, da
    /// maior área para a menor, vão à esquerda enquanto ela não passa de 1,15 vez a direita; em cada lado, pela ordem
    /// da mesa, cada cor ganha uma faixa da altura proporcional à sua área.
    /// </summary>
    public static class CutPiles
    {
        /// <summary>As duas áreas livres (x0, y0, x1, y1) na tela de 1920 × 1080 (HTML: lados).</summary>
        public static readonly double4[] Sides = { new double4(170, 330, 700, 960), new double4(1220, 130, 1770, 720) };

        /// <summary>Os montes das cores com peças, com a área de cada uma.</summary>
        public static IReadOnlyList<CutPile> Arrange(IReadOnlyList<(ColorFamily Family, double Area)> families)
        {
            var order = SheetOptions.FamilyOrder.ToList();
            var area = families.ToDictionary(f => f.Family, f => f.Area);
            var present = order.Where(area.ContainsKey).ToList();
            var total = new double[2];
            var groups = new[] { new List<ColorFamily>(), new List<ColorFamily>() };
            // HTML: [...fams].sort((a, b) => ar(b) − ar(a)), estável.
            foreach (var f in present.OrderByDescending(f => area[f]))
            {
                var k = total[0] <= total[1] * 1.15 ? 0 : 1;
                groups[k].Add(f);
                total[k] += area[f];
            }

            var piles = new List<CutPile>();
            for (var k = 0; k < 2; k++)
            {
                var side = Sides[k];
                var y = side.y;
                var i = 0;
                foreach (var f in groups[k].OrderBy(order.IndexOf))
                {
                    var h = (side.w - side.y) * area[f] / (total[k] != 0 ? total[k] : 1);
                    piles.Add(new CutPile(f, k, new double4(side.x, y, side.z, y + h), (uint)(4242 + i * 977 + k * 31)));
                    y += h;
                    i++;
                }
            }
            return piles;
        }
    }
}
