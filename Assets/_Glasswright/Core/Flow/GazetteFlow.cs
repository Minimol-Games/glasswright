using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.Economy;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// E13, B14 · o título novo sai na Gazeta de Merrowby na manhã seguinte à entrega, e o recorte fica no caderno.
    /// HTML: NV.tituloMomento, GW94.gzDados e o "Guardar o recorte" de GW94.gazeta.
    /// </summary>
    public static class GazetteFlow
    {
        /// <summary>A edição que espera, ou null. No modo Aconchego não há título, e a espera é esquecida.</summary>
        public static GazetteIssue? Pending(GameState s, IGameContent c)
        {
            if (s.PendingTitleIndex == null) return null;
            if (s.GlassMode == GlassMode.Relax)
            {
                Forget(s);
                return null;
            }
            var order = s.PendingTitleOrder;
            if (order == null || !s.Orders.Has(order))
                order = c.OrderSequence.LastOrDefault(e => s.Orders.Has(e) && s.Orders[e] == OrderStage.Delivered);
            return new GazetteIssue(TitleRules.CurrentTitleIndex(s.Prestige, c.TitleThresholds), order);
        }

        /// <summary>Guarda o recorte da edição, um por título.</summary>
        public static void Keep(GameState s, GazetteIssue issue)
        {
            s.GazetteCuttings.RemoveAll(x => x.TitleIndex == issue.TitleIndex);
            s.GazetteCuttings.Add(new GazetteCutting { TitleIndex = issue.TitleIndex, OrderId = issue.OrderId, Day = s.Day });
            Forget(s);
        }

        private static void Forget(GameState s)
        {
            s.PendingTitleIndex = null;
            s.PendingTitleOrder = null;
        }
    }
}
