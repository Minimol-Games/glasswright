using System;
using System.Collections.Generic;
using System.Globalization;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>Família de uma cor do desenho e o id do HTML de cada família.</summary>
    public static class ColorFamilies
    {
        private static readonly string[] HtmlIds = { "vermelhos", "amarelos", "verdes", "azuis", "roxos", "neutros" };
        private static readonly Dictionary<string, ColorFamily> Cache = new Dictionary<string, ColorFamily>();

        /// <summary>Id do HTML (vermelhos, amarelos…).</summary>
        public static string HtmlId(this ColorFamily family) => HtmlIds[(int)family];

        /// <summary>Família pelo id do HTML.</summary>
        public static ColorFamily FromHtmlId(string id) => (ColorFamily)Array.IndexOf(HtmlIds, id);

        /// <summary>
        /// Família de uma cor "#rrggbb" (ou "#rgb") pelo matiz, saturação e luminosidade (HSL): pouco saturada, muito
        /// clara ou muito escura é neutra; amarelo escuro também. HTML: bancada Na.
        /// </summary>
        public static ColorFamily Of(string color)
        {
            lock (Cache)
            {
                if (Cache.TryGetValue(color, out var cached)) return cached;
                var hex = color.Replace("#", "");
                if (hex.Length == 3) hex = string.Concat(hex[0], hex[0], hex[1], hex[1], hex[2], hex[2]);
                var v = int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                double t = ((v >> 16) & 255) / 255.0, r = ((v >> 8) & 255) / 255.0, s = (v & 255) / 255.0;
                double i = math.max(t, math.max(r, s)), n = math.min(t, math.min(r, s));
                double c = (i + n) / 2, l = i - n;
                var d = l == 0 ? 0 : c <= .5 ? l / (i + n) : l / (2 - i - n);
                double m = 0;
                if (l != 0)
                {
                    // O % do JS mantém o sinal do dividendo, como o do C#.
                    m = i == t ? (r - s) / l % 6 : i == r ? (s - t) / l + 2 : (t - r) / l + 4;
                    m *= 60;
                    if (m < 0) m += 360;
                }
                ColorFamily family;
                if (d < .22 || c > .86 || c < .16) family = ColorFamily.Neutrals;
                else if (m < 15 || m >= 335) family = ColorFamily.Reds;
                else if (m < 68) family = c > .32 ? ColorFamily.Yellows : ColorFamily.Neutrals;
                else if (m < 170) family = ColorFamily.Greens;
                else if (m < 255) family = ColorFamily.Blues;
                else family = ColorFamily.Purples;
                Cache[color] = family;
                return family;
            }
        }
    }
}
