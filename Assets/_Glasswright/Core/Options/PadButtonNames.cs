using System.Text.RegularExpressions;

namespace Glasswright.Core.Options
{
    /// <summary>A08 · os nomes dos botões em cada marca de controle. HTML: mo (a marca pelo id) e Ji/Z8 (os nomes).</summary>
    public static class PadButtonNames
    {
        // "Xbox Wireless Controller" também diz "wireless controller": no HTML ele passa por PlayStation.
        private static readonly Regex XboxId = new Regex("045e|xbox|xinput", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex PlayStationId = new Regex("054c|sony|playstation|dualsense|dualshock|wireless controller",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex NintendoId = new Regex("057e|nintendo|pro ?controller|joy-?con",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>A marca pelo que o controle diz de si (nome, fabricante e tipo); sem pista, Xbox.</summary>
        public static PadFamily FamilyOf(string id)
        {
            if (string.IsNullOrEmpty(id) || XboxId.IsMatch(id)) return PadFamily.Xbox;
            if (PlayStationId.IsMatch(id)) return PadFamily.PlayStation;
            return NintendoId.IsMatch(id) ? PadFamily.Nintendo : PadFamily.Xbox;
        }

        /// <summary>O nome, na marca, do botão que no Xbox se chama <paramref name="xbox"/>; o resto fica como está.</summary>
        public static string Of(PadFamily family, string xbox) => family switch
        {
            PadFamily.PlayStation => xbox switch
            {
                "A" => "\u2715",
                "B" => "\u25CB",
                "X" => "\u25A1",
                "Y" => "\u25B3",
                "LB" => "L1",
                "RB" => "R1",
                "LT" => "L2",
                "RT" => "R2",
                _ => xbox,
            },
            // O nome é o da posição: o botão de baixo, A no Xbox, é o B da Nintendo.
            PadFamily.Nintendo => xbox switch
            {
                "A" => "B",
                "B" => "A",
                "X" => "Y",
                "Y" => "X",
                "LB" => "L",
                "RB" => "R",
                "LT" => "ZL",
                "RT" => "ZR",
                _ => xbox,
            },
            _ => xbox,
        };
    }
}
