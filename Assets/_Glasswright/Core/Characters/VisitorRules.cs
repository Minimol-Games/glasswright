using Glasswright.Core.House;
using Glasswright.Core.State;

namespace Glasswright.Core.Characters
{
    /// <summary>
    /// F02, C18 · quem aparece em casa: o Sr. Tobin no pátio enquanto há o que carregar, e quem bate à porta de manhã.
    /// HTML: GWFIG.tobinPresente, NV.vidTobin e GWbatida.
    /// </summary>
    public static class VisitorRules
    {
        /// <summary>As falas do Sr. Tobin quando traz vidro (tobin.chega1 a 3).</summary>
        public const int TobinArrivalLines = 3;

        /// <summary>
        /// O Sr. Tobin está no pátio: há vidro na charrete, ou painéis no cavalete, no caixote ou na carroça.
        /// HTML: GWFIG.tobinPresente.
        /// </summary>
        public static bool TobinInTheYard(GameState s) =>
            DayCard.CartInTheYard(s) || s.Panels is PanelsLocation.Yard or PanelsLocation.Crate or PanelsLocation.Cart;

        /// <summary>
        /// Quem bate à porta nesta manhã, ou null. O vidro que chegou vem antes do correio, e cada um só bate uma vez.
        /// HTML: NV.vidTobin() || (de.mail.length &amp;&amp; !de.mailDone ? GWbatida(…) : …).
        /// </summary>
        public static CharacterId? AnswerTheDoor(GameState s)
        {
            if (s.Glass != null && s.Glass.TobinHasNews)
            {
                s.Glass.TobinHasNews = false;
                if (DayCard.CartInTheYard(s))
                {
                    s.Glass.TobinVisits++;
                    return CharacterId.Tobin;
                }
            }
            if (s.Mail.Count == 0 || s.MailDone || s.PostmanDay == s.Day) return null;
            s.PostmanDay = s.Day;
            return CharacterId.Pell;
        }

        /// <summary>A fala do Sr. Tobin à porta; elas se revezam (HTML: v.nt = (v.nt || 0) + 1; v.nt % 3 + 1).</summary>
        public static int TobinLineAtTheDoor(GameState s) => (s.Glass?.TobinVisits ?? 0) % TobinArrivalLines;

        /// <summary>A fala dele junto da charrete, que não repete a da porta (HTML: ((v.nt || 1) + 2) % 3 + 1).</summary>
        public static int TobinLineAtTheCart(GameState s)
        {
            var visits = s.Glass?.TobinVisits ?? 0;
            return ((visits == 0 ? 1 : visits) + 2) % TobinArrivalLines;
        }
    }
}
