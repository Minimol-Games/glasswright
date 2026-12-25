using System;
using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.State;

namespace Glasswright.Core.Notebook
{
    /// <summary>
    /// E07 · a aba Ofício do caderno: as últimas linhas do livro-caixa, as janelas da demo e o que cada encomenda
    /// ensinou. O título vem do <see cref="Economy.TitleRules"/>. HTML: SCR.cad pgOfi.
    /// </summary>
    public static class CraftPage
    {
        /// <summary>As últimas linhas do livro que cabem na folha, da mais antiga à mais nova (HTML: ult).</summary>
        public static List<LedgerEntry> LastEntries(GameState s, int visible) =>
            s.Ledger.GetRange(OlderEntries(s, visible), Math.Min(visible, s.Ledger.Count));

        /// <summary>Quantas linhas ficam "nas folhas de trás".</summary>
        public static int OlderEntries(GameState s, int visible) => Math.Max(0, s.Ledger.Count - visible);

        /// <summary>O estado de uma encomenda da demo em "Janelas feitas".</summary>
        public static CraftWindow Window(GameState s, string orderId)
        {
            if (!s.Orders.Has(orderId)) return CraftWindow.Unseen;
            if (s.Orders[orderId] == OrderStage.Delivered) return CraftWindow.Done;
            // HTML: emCurso.
            return orderId == s.CurrentOrder && GuidanceRules.HasActiveOrder(s) ? CraftWindow.Working : CraftWindow.New;
        }

        /// <summary>As últimas encomendas aceitas, cada uma com a sua lição (HTML: sei).</summary>
        public static List<string> Lessons(GameState s, IGameContent c, int visible)
        {
            var list = new List<string>();
            foreach (var id in c.OrderSequence)
                if (s.Orders.Has(id) && s.Orders[id] != OrderStage.Letter) list.Add(id);
            if (list.Count > visible) list.RemoveRange(0, list.Count - visible);
            return list;
        }
    }
}
