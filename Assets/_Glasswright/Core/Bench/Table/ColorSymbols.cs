using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// H · os símbolos de cor sobre as peças (HTML: opção acesso.simbolos; com ela ligada, segurar Alt põe sobre cada
    /// vidro solto o símbolo da família, em DM Sans 700 26px com contorno escuro de 5 px e miolo creme). Px da mesa.
    /// </summary>
    public static class ColorSymbols
    {
        /// <summary>O corpo do símbolo (HTML: font = "700 26px DM Sans").</summary>
        public const double Size = 26;

        /// <summary>A largura do contorno (HTML: lineWidth = 5).</summary>
        public const double StrokeWidth = 5;

        /// <summary>O contorno, rgba(19, 17, 27, ,85).</summary>
        public static readonly int3 StrokeRgb = new int3(19, 17, 27);

        /// <summary>O alfa do contorno.</summary>
        public const double StrokeAlpha = .85;

        /// <summary>O miolo, #FFF3D6.</summary>
        public static readonly int3 FillRgb = new int3(255, 243, 214);

        /// <summary>Quanto o símbolo da peça na mão sobe além da peça (HTML: m − 6).</summary>
        public const double HeldRise = 6;

        private const double LiftRise = 6; // HTML: m −= 6K

        /// <summary>O símbolo da família (HTML: {vermelhos: "●", amarelos: "▲", …}[o.fam]).</summary>
        public static ColorSymbol For(ColorFamily family) => family switch
        {
            ColorFamily.Reds => ColorSymbol.Circle,
            ColorFamily.Yellows => ColorSymbol.Triangle,
            ColorFamily.Greens => ColorSymbol.Square,
            ColorFamily.Blues => ColorSymbol.Diamond,
            ColorFamily.Purples => ColorSymbol.Star,
            _ => ColorSymbol.Cross,
        };

        /// <summary>
        /// Se a peça leva símbolo: vidro solto na mesa (HTML: !o.enc &amp;&amp; o.tipo === "vidro"), com família.
        /// </summary>
        public static bool Shows(TablePiece piece) =>
            !piece.Placed && !piece.IsLead && !piece.OffTable && piece.Shape.Family.HasValue;

        /// <summary>
        /// O centro do símbolo: o ponto da peça; na mão, com o puxão para o alvo, subindo com a peça e mais 6 px
        /// (HTML: fillText(w, d, m − (s ? 6 : 0)), com m já menos 6K).
        /// </summary>
        public static double2 Anchor(double2 position, bool held, double2 offset, double lift) =>
            held ? position + offset - new double2(0, LiftRise * lift + HeldRise) : position;
    }
}
