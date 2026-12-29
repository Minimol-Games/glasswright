using System.Globalization;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · contas de cor do vidro da bancada, em hex "#rrggbb" como no HTML: mistura linear dos bytes (sem gama),
    /// clarear, escurecer e a variação de cor de cada região do desenho.
    /// </summary>
    public static class GlassColors
    {
        /// <summary>Bytes (r, g, b) de "#rrggbb" ou "#rgb". HTML: bancada e3.</summary>
        public static int3 Parse(string hex)
        {
            var h = hex.Replace("#", "");
            if (h.Length == 3) h = string.Concat(h[0], h[0], h[1], h[1], h[2], h[2]);
            var v = int.Parse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new int3((v >> 16) & 255, (v >> 8) & 255, v & 255);
        }

        /// <summary>"#rrggbb" com cada canal limitado a 0–255 e arredondado como o Math.round do JS. HTML: Fs.</summary>
        public static string ToHex(double r, double g, double b) => "#" + Byte(r) + Byte(g) + Byte(b);

        /// <summary>Mistura de <paramref name="a"/> para <paramref name="b"/> em t, byte a byte. HTML: V3.</summary>
        public static string Mix(string a, string b, double t)
        {
            var p = Parse(a);
            var q = Parse(b);
            return ToHex(Lerp(p.x, q.x, t), Lerp(p.y, q.y, t), Lerp(p.z, q.z, t));
        }

        /// <summary>Clareia t (0–1) em direção ao branco. HTML: D1.</summary>
        public static string Lighten(string color, double t) => Mix(color, "#ffffff", t);

        /// <summary>Escurece t (0–1) em direção ao preto. HTML: X2.</summary>
        public static string Darken(string color, double t) => Mix(color, "#000000", t);

        /// <summary>
        /// Cor da região <paramref name="regionIndex"/> do desenho com a variação de cada peça: um sorteio em ±6 %
        /// (±11 % no V01 e no V10) que clareia ou escurece. HTML: bancada Ci, com a semente = índice da região (Le).
        /// </summary>
        public static string RegionTint(StainedGlass glass, int regionIndex) => RegionTint(glass, regionIndex, regionIndex);

        /// <summary>O mesmo com a semente à parte (HTML: Ci(r, a, s), s = folha + 3 na mesa de corte).</summary>
        public static string RegionTint(StainedGlass glass, int regionIndex, int seedIndex)
        {
            // HTML: C2(Q1(id) ^ índice·2654435761); o produto é exato em double e o ^ fica com os 32 bits de baixo.
            var seed = unchecked(CutHash.Fnv1a(glass.Id) ^ (uint)(seedIndex * 2654435761L));
            var amplitude = glass.Id == "V01" || glass.Id == "V10" ? .11 : .06; // HTML: wi
            var s = new CutRandom(seed).Between(-amplitude, amplitude);
            var color = glass.Regions[regionIndex].Color;
            return s >= 0 ? Lighten(color, s) : Darken(color, -s);
        }

        private static double Lerp(double a, double b, double t) => a + (b - a) * t; // HTML: w2

        private static string Byte(double v) =>
            ((int)math.floor(math.clamp(v, 0, 255) + .5)).ToString("x2", CultureInfo.InvariantCulture);
    }
}
