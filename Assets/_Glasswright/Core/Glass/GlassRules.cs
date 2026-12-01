using System.Collections.Generic;
using System.Globalization;
using Unity.Mathematics;

namespace Glasswright.Core.Glass
{
    /// <summary>
    /// B06 · o vidro como recurso: área da janela, vidro necessário por família e custo na Glass Co.
    /// Contas em double, com o arredondamento do JS (CONVENCOES §5).
    /// </summary>
    public static class GlassRules
    {
        /// <summary>1 px do desenho do vitral = 1,5 mm. HTML: app.js NV.vidArea (L15630).</summary>
        public const double MetersPerPixel = 0.0015;

        /// <summary>Mínimo por família no vidro necessário. HTML: NV.vidNeed.</summary>
        public const double MinimumPerFamily = 0.1;

        /// <summary>Repartição usada quando a encomenda não tem VIDSPLIT. HTML: NV.vidNeed.</summary>
        public static GlassAmounts DefaultSplit() =>
            new GlassAmounts().Set("az", 0.5).Set("am", 0.3).Set("cl", 0.2);

        /// <summary>Arredonda a 0,1. HTML: NV.r1 = Math.round(x * 10 + 1e-6) / 10.</summary>
        public static double RoundTenth(double x) => JsRound(x * 10 + 1e-6) / 10;

        /// <summary>"0,6 m²" (PT/ES com vírgula, EN com ponto). HTML: NV.m2Txt.</summary>
        public static string FormatSquareMeters(double x, char decimalSeparator)
        {
            var text = RoundTenth(x).ToString("0.0", CultureInfo.InvariantCulture);
            if (decimalSeparator != '.') text = text.Replace('.', decimalSeparator);
            return text + " m²";
        }

        /// <summary>Área em m² do vitral de w×h px. HTML: NV.vidArea = W·0,0015 · H·0,0015 (mesma ordem de operações).</summary>
        public static double WindowArea(int widthPx, int heightPx) =>
            widthPx * MetersPerPixel * heightPx * MetersPerPixel;

        /// <summary>
        /// Vidro necessário por família: max(0,1; r1(área × fração)), na ordem da repartição.
        /// HTML: NV.vidNeed (e NV.galNeed, com a área da galeria).
        /// </summary>
        public static GlassAmounts Need(double area, GlassAmounts split)
        {
            split ??= DefaultSplit();
            var need = new GlassAmounts();
            foreach (var family in split.Families)
                need.Set(family, math.max(MinimumPerFamily, RoundTenth(area * split.Get(family))));
            return need;
        }

        /// <summary>
        /// Custo em xelins: cada família arredonda para cima em 0,2 m², vezes o preço por m², e o total
        /// arredonda ao inteiro. HTML: NV.vidCusto = round(Σ ceil(q·5 − 1e-6)/5 · FAMPRECO).
        /// </summary>
        public static int Cost(GlassAmounts amounts, IReadOnlyDictionary<string, int> pricePerSquareMeter)
        {
            double total = 0;
            foreach (var family in amounts.Families)
            {
                pricePerSquareMeter.TryGetValue(family, out var price);
                total += math.ceil(amounts.Get(family) * 5 - 1e-6) / 5 * price;
            }
            return (int)JsRound(total);
        }

        /// <summary>Math.round do JS: sobe no ,5 (inclusive negativos). CONVENCOES §5.</summary>
        private static double JsRound(double x) => math.floor(x + 0.5);
    }
}
