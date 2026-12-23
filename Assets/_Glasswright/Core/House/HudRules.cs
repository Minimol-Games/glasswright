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
    }
}
