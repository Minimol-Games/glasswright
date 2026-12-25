using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;

namespace Glasswright.Core.Notebook
{
    /// <summary>
    /// E07 · o que a página Hoje do caderno mostra: o passo de agora com o atalho, até duas coisas para depois e as
    /// encomendas abertas. HTML: SCR.cad agora, destino, depois e abertas. O passo vem de uma fonte só,
    /// <see cref="GuidanceRules.NextStep"/>.
    /// </summary>
    public static class TodayPage
    {
        private const int LaterCount = 2;

        /// <summary>O passo de agora (HTML: agora).</summary>
        public static TodayStep Now(GameState s, IGameContent c)
        {
            var step = GuidanceRules.NextStep(s, c);
            var place = Place(s, c, step.Kind, out var cost);
            return new TodayStep(step.Kind, OrderOf(s), place, cost);
        }

        /// <summary>As encomendas que chegaram e não foram entregues, na ordem da demo (HTML: abertas).</summary>
        public static List<string> OpenOrders(GameState s, IGameContent c)
        {
            var list = new List<string>();
            foreach (var e in c.OrderSequence)
                if (s.Orders.Has(e) && s.Orders[e] != OrderStage.Delivered) list.Add(e);
            return list;
        }

        /// <summary>Já houve uma entrega (HTML: jaEntregou).</summary>
        public static bool AnyDelivered(GameState s, IGameContent c)
        {
            foreach (var e in c.OrderSequence)
                if (s.Orders[e] == OrderStage.Delivered) return true;
            return false;
        }

        /// <summary>O preço do vidro que falta, se dá para pedir daqui e a lata paga; senão 0.</summary>
        public static int QuickOrderCost(GameState s, IGameContent c)
        {
            if (!GalleryFlow.CanQuickOrder(s, c)) return 0;
            var target = GuidanceRules.GlassTarget(s);
            if (target == null) return 0;
            var cost = GlassRules.Cost(GlassFlow.Shortfall(s, c, target), c.FamilyPrices);
            return s.Coins >= cost ? cost : 0;
        }

        /// <summary>
        /// As outras saídas do momento, até duas; a primeira que é o próprio passo de agora fica de fora (HTML: depois).
        /// </summary>
        public static List<LaterKind> Later(GameState s, IGameContent c)
        {
            var list = new List<LaterKind>();
            var skipped = false;
            var glassOnTheWay = s.Glass != null && s.Glass.Guarded.Count > 0 && s.Glass.Ordered != null && s.Glass.Cargo == null;
            foreach (var exit in GuidanceRules.Exits(s, c))
            {
                if (!skipped && IsTheMainStep(s, exit))
                {
                    skipped = true;
                    continue;
                }
                if (list.Count < LaterCount && LaterOf(s, c, exit, glassOnTheWay) is { } kind) list.Add(kind);
            }
            return list;
        }

        /// <summary>
        /// Tudo o que está a caminho ou chegou e espera, na ordem das etiquetas: vidro, pacote, discos e os vales numa
        /// etiqueta só (HTML: NV.aCaminho).
        /// </summary>
        public static List<ArrivalTag> Arrivals(GameState s)
        {
            var list = new List<ArrivalTag>();
            if (s.Glass?.Cargo != null && s.Glass.Cargo.Count > 0) list.Add(new ArrivalTag(ArrivingKind.Glass, true));
            if (s.Glass?.Ordered != null && s.Glass.Ordered.Count > 0) list.Add(new ArrivalTag(ArrivingKind.Glass));
            if (s.PackagesMailed.Count > 0) list.Add(new ArrivalTag(ArrivingKind.Package, true));
            if (s.Package.Count > 0) list.Add(new ArrivalTag(ArrivingKind.Package));
            if (s.OrderedRecords.Exists(r => r.Mailed)) list.Add(new ArrivalTag(ArrivingKind.Record, true));
            var days = new SortedSet<int>();
            foreach (var r in s.OrderedRecords)
                if (!r.Mailed) days.Add(r.ArrivalDay);
            foreach (var d in days) list.Add(new ArrivalTag(ArrivingKind.Record, false, d));
            if (s.Pending.Exists(p => !p.Mailed && !p.RecordsOnly)) list.Add(new ArrivalTag(ArrivingKind.Payment));
            return list;
        }

        /// <summary>
        /// A galeria de Bath compra agora: conta aberta, um desenho já montado e nenhum painel de encomenda na mesa
        /// (HTML: galPode).
        /// </summary>
        public static bool GalleryBuys(GameState s, IGameContent c) =>
            s.GalleryUnlocked && GuidanceRules.BuiltDesigns(s, c).Count > 0
            && !(GuidanceRules.HasActiveOrder(s) && s.Built && s.Panels == PanelsLocation.Table);

        // HTML: eid de agora: a encomenda em produção, a carta de encomenda no correio, ou a guardada com o correio vazio.
        private static string OrderOf(GameState s)
        {
            if (GuidanceRules.HasActiveOrder(s)) return s.CurrentOrder;
            var letter = s.Mail.Find(m => m.Kind == MailKind.Order && s.Orders[m.OrderId] == OrderStage.Letter);
            if (letter != null) return letter.OrderId;
            return s.Mail.Count == 0 && s.Glass != null && s.Glass.Guarded.Count > 0 ? s.Glass.Guarded[0] : null;
        }

        // HTML: destino, que reconhece o passo pelo texto.
        internal static NotebookPlace Place(GameState s, IGameContent c, NextStepKind kind, out int cost)
        {
            cost = 0;
            switch (kind)
            {
                case NextStepKind.BuyMissingGlass:
                    cost = QuickOrderCost(s, c);
                    if (cost > 0) return NotebookPlace.OrderGlassHere;
                    return GlassCoFlow.IsOpen(s, c) ? NotebookPlace.GlassCo : NotebookPlace.None;
                case NextStepKind.EarnInGallery:
                    return s.GalleryUnlocked ? NotebookPlace.GalleryFolder : NotebookPlace.None;
                case NextStepKind.TurnPage:
                case NextStepKind.TurnPageCartBringsGlass:
                case NextStepKind.CloseDayCartBringsGlass:
                    return NotebookPlace.Calendar;
                case NextStepKind.OpenOrderLetter:
                case NextStepKind.ReadMail:
                    return NotebookPlace.Mail;
                case NextStepKind.AcceptGuardedLetter:
                case NextStepKind.FollowOrder:
                    return NotebookPlace.OrderBoard;
                case NextStepKind.MeasureWindow:
                case NextStepKind.InstallWindow:
                case NextStepKind.MeasureGlassArrivesTomorrow:
                case NextStepKind.MeasureAndBuyGlass:
                    return NotebookPlace.Map;
                case NextStepKind.BuildOnTable:
                case NextStepKind.CarryPanelsToYard:
                case NextStepKind.BuildGalleryBoard:
                case NextStepKind.CarryGalleryToCrate:
                    return NotebookPlace.Table;
                case NextStepKind.PackAndShip:
                case NextStepKind.PackAndLoad:
                    return NotebookPlace.Crate;
                case NextStepKind.ShipGalleryCrateFirst:
                case NextStepKind.DispatchWithTobin:
                case NextStepKind.UnloadCart:
                case NextStepKind.ShipGalleryToBath:
                    return NotebookPlace.Cart;
                default:
                    return NotebookPlace.None;
            }
        }

        // HTML: prim e meu.
        private static bool IsTheMainStep(GameState s, ExitKind exit)
        {
            if (GuidanceRules.HasActiveOrder(s)) return exit == ExitKind.CurrentOrder;
            if (s.Mail.Count > 0) return exit == ExitKind.Mail;
            if (s.Glass != null && s.Glass.Guarded.Count > 0)
                return exit == ExitKind.GuardedLetter || exit == ExitKind.UnloadCart || exit == ExitKind.BuyGlass
                    || exit == ExitKind.GalleryFolder || exit == ExitKind.CloseDay;
            return exit == (s.ActiveBoard != null ? ExitKind.Gallery : ExitKind.CloseDay);
        }

        private static LaterKind? LaterOf(GameState s, IGameContent c, ExitKind exit, bool glassOnTheWay)
        {
            switch (exit)
            {
                case ExitKind.Mail: return LaterKind.ReadMail;
                case ExitKind.Gallery:
                    return s.ActiveBoard.Stage == BoardStage.Built ? LaterKind.CrateGallery
                        : s.ActiveBoard.Stage == BoardStage.Crate ? LaterKind.ShipGallery
                        : LaterKind.BuildGallery;
                case ExitKind.GuardedLetter: return LaterKind.AcceptGuarded;
                case ExitKind.UnloadCart: return LaterKind.UnloadCart;
                case ExitKind.BuyGlass:
                    if (!GlassCoFlow.IsOpen(s, c)) return null;
                    return QuickOrderCost(s, c) > 0 ? LaterKind.OrderGlassHere : LaterKind.BuyGlass;
                case ExitKind.GalleryFolder: return LaterKind.GalleryFolder;
                case ExitKind.CloseDay: return glassOnTheWay ? LaterKind.TurnPage : (LaterKind?)null;
                default: return null;
            }
        }
    }
}
