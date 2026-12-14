using System;
using System.Globalization;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D08 · a cor do vidro no espaço CIELAB, para agrupar as peças pela paleta do vitral (HTML: A7, U9).
    /// </summary>
    internal static class GlassLab
    {
        /// <summary>
        /// L*, a*, b* do hex: sRGB linear, XYZ com o branco D65 e a curva do Lab (HTML: A7, com o Math.cbrt e o ** 2.4
        /// do JS).
        /// </summary>
        public static double[] Of(string hex)
        {
            var v = int.Parse(hex.TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            double a = Linear(v >> 16 & 255), o = Linear(v >> 8 & 255), t = Linear(v & 255);
            var r = (a * .4124 + o * .3576 + t * .1805) / .95047;
            var s = a * .2126 + o * .7152 + t * .0722;
            var i = (a * .0193 + o * .1192 + t * .9505) / 1.08883;
            return new[] { 116 * F(s) - 16, 500 * (F(r) - F(s)), 200 * (F(s) - F(i)) };

            static double Linear(int c)
            {
                var x = c / 255.0;
                return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4);
            }

            static double F(double c) => c > .008856 ? Math.Cbrt(c) : 7.787 * c + 16.0 / 116;
        }

        /// <summary>A distância entre duas cores Lab, com o Math.hypot do V8 (HTML: U9).</summary>
        public static double Distance(double[] e, double[] a) =>
            SolderJoints.JsHypot(e[0] - a[0], e[1] - a[1], e[2] - a[2]);
    }
}
