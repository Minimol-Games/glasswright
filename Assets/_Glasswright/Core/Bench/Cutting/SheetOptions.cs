using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cutting
{
    /// <summary>
    /// D02 · as folhas da mesa de corte: 3 opções por cor, que mudam a cor e o vidro das regiões do vitral (HTML: GW10_OPC,
    /// gw10_cor, gw10_aplicarFolhas).
    /// </summary>
    public static class SheetOptions
    {
        /// <summary>Catedral, opalescente e martelado, na ordem da estante (teclas 1, 2, 3).</summary>
        public static readonly IReadOnlyList<SheetOption> All = new[]
        {
            new SheetOption("catedral", null, 0, 1, 0),
            new SheetOption("opalescente", "opalescente", 0, .72, .075),
            new SheetOption("martelado", "martelado", -7, 1.15, -.075),
        };

        /// <summary>A ordem das cores na mesa de corte e nos montes (HTML: ordem).</summary>
        public static readonly IReadOnlyList<ColorFamily> FamilyOrder = new[]
        {
            ColorFamily.Yellows, ColorFamily.Reds, ColorFamily.Purples, ColorFamily.Blues, ColorFamily.Greens,
            ColorFamily.Neutrals,
        };

        /// <summary>
        /// A cor de <paramref name="hex"/> na folha <paramref name="option"/> para a família <paramref name="family"/>: a
        /// catedral não muda; nas outras, o matiz anda dh (invertido nos azuis, ×−1,4 nos verdes), a saturação vezes ds e
        /// a luz mais dl (metade nos claros). HTML: gw10_cor.
        /// </summary>
        public static string Color(string hex, int option, ColorFamily family)
        {
            var o = All[option];
            if (option == 0) return hex;
            var (h, s, l) = Hsl(hex);
            var dh = family == ColorFamily.Greens ? -o.HueShift * 1.4 : family == ColorFamily.Blues ? -o.HueShift : o.HueShift;
            return Hex(h + dh, s * o.SaturationScale, l + o.LightnessShift * (family == ColorFamily.Neutrals ? .5 : 1));
        }

        /// <summary>
        /// O vidro de uma região com o vidro original <paramref name="glass"/> na folha <paramref name="option"/>: o da
        /// folha, salvo no vidro pintado e na joia, que ficam (HTML: gw10_aplicarFolhas).
        /// </summary>
        public static string Glass(string glass, int option)
        {
            var g = All[option].Glass;
            return g != null && glass != "pintado" && glass != "joia" ? g : glass;
        }

        /// <summary>
        /// O vitral com as folhas escolhidas: cada região pega a cor e o vidro da folha da sua família (a família pela
        /// cor original). Sem folhas, o mesmo vitral. HTML: gw10_aplicarFolhas.
        /// </summary>
        public static StainedGlass Apply(StainedGlass glass, IReadOnlyDictionary<ColorFamily, int> sheets)
        {
            if (sheets == null || sheets.Values.All(o => o == 0)) return glass;
            var regions = glass.Regions.Select(r =>
            {
                var family = ColorFamilies.Of(r.Color);
                var option = sheets.TryGetValue(family, out var o) ? o : 0;
                return new StainedGlassRegion(r.Points, Color(r.Color, option, family), Glass(r.Glass, option), r.Tag);
            }).ToList();
            return new StainedGlass(glass.Id, glass.Shape, glass.Width, glass.Height, glass.Silhouette, regions,
                glass.OnePiecePerRegion, glass.Paint, glass.LeadWidth);
        }

        // HTML: gw10_hsl.
        private static (double H, double S, double L) Hsl(string hex)
        {
            var n = int.Parse(hex.Replace("#", ""), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            double r = ((n >> 16) & 255) / 255.0, g = ((n >> 8) & 255) / 255.0, b = (n & 255) / 255.0;
            double max = math.max(r, math.max(g, b)), min = math.min(r, math.min(g, b)), l = (max + min) / 2, d = max - min;
            var s = d != 0 ? l > .5 ? d / (2 - max - min) : d / (max + min) : 0;
            double h = 0;
            if (d != 0)
            {
                // O % do JS mantém o sinal do dividendo, como o do C#.
                h = max == r ? (g - b) / d % 6 : max == g ? (b - r) / d + 2 : (r - g) / d + 4;
                h *= 60;
                if (h < 0) h += 360;
            }
            return (h, s, l);
        }

        // HTML: gw10_hex, com Math.round = floor(x + ,5).
        private static string Hex(double h, double s, double l)
        {
            h = (h % 360 + 360) % 360;
            s = math.saturate(s);
            l = math.saturate(l);
            double c = (1 - math.abs(2 * l - 1)) * s, x = c * (1 - math.abs(h / 60 % 2 - 1)), m = l - c / 2;
            var (r, g, b) = h < 60 ? (c, x, 0.0) : h < 120 ? (x, c, 0.0) : h < 180 ? (0.0, c, x)
                : h < 240 ? (0.0, x, c) : h < 300 ? (x, 0.0, c) : (c, 0.0, x);
            return "#" + Byte(r + m) + Byte(g + m) + Byte(b + m);
        }

        private static string Byte(double v) =>
            ((int)math.floor(v * 255 + .5)).ToString("X2", CultureInfo.InvariantCulture);
    }
}
