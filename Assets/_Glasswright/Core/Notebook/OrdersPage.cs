using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.State;

namespace Glasswright.Core.Notebook
{
    /// <summary>
    /// E07 · a aba Encomendas do caderno: as que chegaram, a que abre primeiro e, para cada uma, o passo, a medida, a
    /// lista de vidro e o recibo. HTML: SCR.cad pgEnc, agoraDe, medida e vidro.
    /// </summary>
    public static class OrdersPage
    {
        /// <summary>Quantas encomendas o jogo completo tem além das da demo (HTML: M2, E01 a E12, menos NV.ordem).</summary>
        public const int FullGameExtra = 6;

        /// <summary>As encomendas que já chegaram, na ordem da demo (HTML: lista).</summary>
        public static List<string> Listed(GameState s, IGameContent c)
        {
            var list = new List<string>();
            foreach (var e in c.OrderSequence)
                if (s.Orders.Has(e)) list.Add(e);
            return list;
        }

        /// <summary>A encomenda que abre escolhida: a do passo de agora, a 1ª aberta ou a última; null sem nenhuma.</summary>
        public static string Default(GameState s, IGameContent c)
        {
            var now = TodayPage.Now(s, c).OrderId;
            if (now != null && s.Orders.Has(now)) return now;
            var open = TodayPage.OpenOrders(s, c);
            if (open.Count > 0) return open[0];
            var all = Listed(s, c);
            return all.Count > 0 ? all[all.Count - 1] : null;
        }

        /// <summary>O passo desta encomenda: o de agora, ou o da carta que espera vidro no quadro (HTML: agoraDe).</summary>
        public static TodayStep? StepOf(GameState s, IGameContent c, string orderId)
        {
            var now = TodayPage.Now(s, c);
            if (now.OrderId == orderId) return now;
            var g = s.Glass;
            if (g == null || g.Guarded.Count == 0 || g.Guarded[0] != orderId || GuidanceRules.HasActiveOrder(s)) return null;
            var kind = GlassFlow.HasGlassFor(s, c, orderId) ? NextStepKind.AcceptGuardedLetter
                : g.Cargo != null ? NextStepKind.UnloadCart
                : g.Ordered != null ? NextStepKind.CloseDayCartBringsGlass
                : s.Coins >= GlassRules.Cost(GlassFlow.Shortfall(s, c, orderId), c.FamilyPrices) ? NextStepKind.BuyMissingGlass
                : NextStepKind.EarnInGallery;
            var place = TodayPage.Place(s, c, kind, out var cost);
            return new TodayStep(kind, orderId, place, cost);
        }

        /// <summary>O bilhete da página da encomenda.</summary>
        public static OrderNote Note(GameState s, IGameContent c, string orderId)
        {
            if (s.Orders[orderId] == OrderStage.Delivered) return OrderNote.None;
            if (TodayPage.Now(s, c).OrderId == orderId) return OrderNote.Now;
            if (StepOf(s, c, orderId) != null) return OrderNote.OwnStep;
            // HTML: noCorreio.
            return s.Orders[orderId] == OrderStage.Letter && s.Mail.Exists(m => m.Kind == MailKind.Order && m.OrderId == orderId)
                ? OrderNote.LetterInMail
                : OrderNote.Waiting;
        }

        /// <summary>A medida do vão já se sabe: entregue, ou em andamento e medida (HTML: medida, sabe).</summary>
        public static bool SizeKnown(GameState s, string orderId) =>
            s.Orders[orderId] == OrderStage.Delivered || IsWorking(s, orderId) && s.Measured;

        /// <summary>
        /// A lista de vidro da página, ou null: sem a medida ainda não há o que separar na estante (HTML: vidro, v10.2).
        /// </summary>
        public static ShoppingList Glass(GameState s, IGameContent c, string orderId)
        {
            var list = ShoppingList.For(s, c, orderId);
            return list != null && list.SetAside && !SizeKnown(s, orderId) ? null : list;
        }

        /// <summary>O atalho "Ir à Glass Co." no pé da lista: falta vidro e a loja está aberta (HTML: loja).</summary>
        public static bool ShopShortcut(GameState s, IGameContent c, ShoppingList list) =>
            list != null && list.Any(ShoppingStatus.Missing) && GlassCoFlow.IsOpen(s, c);

        /// <summary>O pagamento de uma encomenda entregue.</summary>
        public static ReceiptStatus Receipt(GameState s, string orderId)
        {
            if (s.Receipts.ContainsKey(orderId)) return ReceiptStatus.Paid;
            return s.Mail.Exists(m => m.Kind == MailKind.Payment && (m.OrderIds?.Contains(orderId) ?? m.OrderId == orderId))
                ? ReceiptStatus.InTheMail
                : ReceiptStatus.OnTheWay;
        }

        // HTML: emCurso.
        private static bool IsWorking(GameState s, string orderId) =>
            orderId == s.CurrentOrder && GuidanceRules.HasActiveOrder(s);
    }
}
