using System.Collections.Generic;
using Glasswright.Core.Notebook;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>E10 · regras do HUD da casa (HTML: NV.hud).</summary>
    public static class HudRules
    {
        /// <summary>
        /// Até aceitar a primeira encomenda, só a Pausa fica no canto: a lata e a data somem (HTML: v6 A-11,
        /// body.gwHudCedo = !de.accepted e toda encomenda sem estado ou em "carta").
        /// </summary>
        public static bool Early(GameState s)
        {
            if (s.Accepted) return false;
            foreach (var id in s.Orders.Ids)
            {
                var stage = s.Orders[id];
                if (stage != OrderStage.NotArrived && stage != OrderStage.Letter) return false;
            }
            return true;
        }

        /// <summary>Quantas etiquetas cabem no prego (HTML: NV.aCaminho().slice(0, 3)).</summary>
        public const int NailTags = 3;

        /// <summary>As etiquetas do prego do HUD: o que já foi pago e ainda não está na mão (HTML: GWL8prego).</summary>
        public static List<ArrivalTag> Nail(GameState s)
        {
            var tags = TodayPage.Arrivals(s);
            if (tags.Count > NailTags) tags.RemoveRange(NailTags, tags.Count - NailTags);
            return tags;
        }
    }
}
