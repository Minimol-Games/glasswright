using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.Glass;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// A12/B11 · o que o jogo diz ao jogador e como sabe se está travado: próximo passo (árvore única de prioridade),
    /// saídas possíveis e incoerências. Só leitura: não muda o estado. HTML: NV.proximoPasso (L24036 + embrulho L24373),
    /// NV.saida (L16993), NV.incoerencias (L16977 + embrulhos L23992 e L24102), NV.diaUtil, NV.vidAlvo.
    /// </summary>
    public static class GuidanceRules
    {
        /// <summary>A encomenda atual está aceita, medida ou montada. HTML: NV.curAtiva.</summary>
        public static bool HasActiveOrder(GameState s) => OrderFlow.HasActiveOrder(s);

        /// <summary>
        /// A encomenda que espera vidro: a aceita sem vidro (enquanto em produção e não montada) ou a 1ª carta guardada.
        /// HTML: NV.vidAlvo (sem o efeito de apagar o semV vencido).
        /// </summary>
        public static string GlassTarget(GameState s)
        {
            var g = s.Glass;
            if (g == null) return null;
            if (!string.IsNullOrEmpty(g.AcceptedWithoutGlass) && s.CurrentOrder == g.AcceptedWithoutGlass && HasActiveOrder(s) && !s.Built)
                return g.AcceptedWithoutGlass;
            return g.Guarded.Count > 0 ? g.Guarded[0] : null;
        }

        /// <summary>O passo de agora. HTML: NV.proximoPasso.</summary>
        public static NextStep NextStep(GameState s, IGameContent c)
        {
            var step = BaseNextStep(s, c);

            // Embrulho L24373: encomenda em produção esperando vidro.
            if (HasActiveOrder(s))
            {
                var target = GlassTarget(s);
                if (target != null && !GlassFlow.HasGlassFor(s, c, target))
                {
                    var g = s.Glass;
                    if (g.Cargo != null && g.Cargo.Count > 0) return new NextStep(NextStepKind.UnloadCart, s.CurrentOrder);
                    if (g.Ordered != null && g.Ordered.Count > 0)
                        return new NextStep(s.Measured ? NextStepKind.TurnPageCartBringsGlass : NextStepKind.MeasureGlassArrivesTomorrow, s.CurrentOrder);
                    if (s.Coins >= GlassRules.Cost(GlassFlow.Shortfall(s, c, target), c.FamilyPrices))
                        return new NextStep(s.Measured ? NextStepKind.BuyMissingGlass : NextStepKind.MeasureAndBuyGlass, s.CurrentOrder);
                    return new NextStep(NextStepKind.EarnInGallery, s.CurrentOrder);
                }
            }
            return step;
        }

        private static NextStep BaseNextStep(GameState s, IGameContent c)
        {
            var guarded = s.Glass != null && s.Glass.Guarded.Count > 0 ? s.Glass.Guarded[0] : null;
            var board = s.ActiveBoard;

            if (HasActiveOrder(s))
            {
                var cur = s.CurrentOrder;
                var galleryCrate = board != null && board.Stage == BoardStage.Crate;
                var isLetter = !c.IsCityOrder(cur);
                if (!s.Measured) return new NextStep(NextStepKind.MeasureWindow, cur);
                if (!s.Built) return new NextStep(NextStepKind.BuildOnTable, cur);
                if (s.Panels == PanelsLocation.Table) return new NextStep(NextStepKind.CarryPanelsToYard, cur);
                var inYard = s.Panels == PanelsLocation.Yard || s.Panels == PanelsLocation.Crate;
                if (galleryCrate && inYard) return new NextStep(NextStepKind.ShipGalleryCrateFirst, cur);
                if (inYard) return new NextStep(isLetter ? NextStepKind.PackAndShip : NextStepKind.PackAndLoad, cur);
                if (s.Panels == PanelsLocation.Cart) return new NextStep(isLetter ? NextStepKind.DispatchWithTobin : NextStepKind.InstallWindow, cur);
                return new NextStep(NextStepKind.FollowOrder, cur);
            }

            var letter = s.Mail.Find(m => m.Kind == MailKind.Order && s.Orders[m.OrderId] == OrderStage.Letter);
            if (letter != null) return new NextStep(NextStepKind.OpenOrderLetter, letter.OrderId);
            if (s.Mail.Count > 0) return new NextStep(NextStepKind.ReadMail);

            if (guarded != null)
            {
                var g = s.Glass;
                if (GlassFlow.HasGlassFor(s, c, guarded)) return new NextStep(NextStepKind.AcceptGuardedLetter, guarded);
                if (g.Cargo != null) return new NextStep(NextStepKind.UnloadCart, guarded);
                if (g.Ordered != null) return new NextStep(NextStepKind.CloseDayCartBringsGlass, guarded);
                if (s.Coins >= GlassRules.Cost(GlassFlow.Shortfall(s, c, guarded), c.FamilyPrices)) return new NextStep(NextStepKind.BuyMissingGlass, guarded);
                return new NextStep(NextStepKind.EarnInGallery, guarded);
            }

            if (board != null && board.Stage == BoardStage.Card) return new NextStep(NextStepKind.BuildGalleryBoard);
            if (board != null && board.Stage == BoardStage.Built) return new NextStep(NextStepKind.CarryGalleryToCrate);
            if (board != null && board.Stage == BoardStage.Crate) return new NextStep(NextStepKind.ShipGalleryToBath);
            return new NextStep(NextStepKind.TurnPage);
        }

        /// <summary>
        /// As saídas possíveis agora; vazia = travado. HTML: NV.saida (sem os pedidos da cidade, desligados, e sem o caco,
        /// código morto). Lê as cartas guardadas já limpas (NV.vidLimpaGuard), sem mudar o estado.
        /// </summary>
        public static List<ExitKind> Exits(GameState s, IGameContent c)
        {
            var exits = new List<ExitKind>();
            if (AllDelivered(s, c) && s.End) return new List<ExitKind> { ExitKind.End };

            var guarded = FirstGuardedLetter(s);
            var noCurrent = string.IsNullOrEmpty(s.CurrentOrder);
            if (HasActiveOrder(s)) exits.Add(ExitKind.CurrentOrder);
            if (s.Mail.Exists(m => m.Kind != MailKind.Order || s.Orders[m.OrderId] == OrderStage.Letter)) exits.Add(ExitKind.Mail);
            if (noCurrent && guarded != null && GlassFlow.HasGlassFor(s, c, guarded)) exits.Add(ExitKind.GuardedLetter);
            var board = s.ActiveBoard;
            if (board != null && (board.Stage == BoardStage.Built || board.Stage == BoardStage.Crate)) exits.Add(ExitKind.Gallery);
            if (board != null && board.Stage == BoardStage.Card) exits.Add(ExitKind.Gallery);
            if (noCurrent && guarded != null && !GlassFlow.HasGlassFor(s, c, guarded))
            {
                var g = s.Glass;
                if (g.Cargo != null) exits.Add(ExitKind.UnloadCart);
                else if (g.Ordered != null) exits.Add(ExitKind.CloseDay);
                else if (s.Coins >= GlassRules.Cost(GlassFlow.Shortfall(s, c, guarded), c.FamilyPrices)) exits.Add(ExitKind.BuyGlass);
                else if (BuiltDesigns(s, c).Count > 0 && s.GalleryUnlocked) exits.Add(ExitKind.GalleryFolder);
            }
            if (exits.Count == 0 && DayIsUseful(s, c)) exits.Add(ExitKind.CloseDay);
            return exits;
        }

        /// <summary>
        /// Virar o dia muda algo: pagamento ou pacote a caminho, agradecimento, vidro pago, postal da Ada, carta por chegar,
        /// dia livre. HTML: NV.diaUtil (sem os pedidos da cidade).
        /// </summary>
        public static bool DayIsUseful(GameState s, IGameContent c)
        {
            if (s.Pending.Exists(p => !p.Mailed)) return true;
            if (s.Package.Count > 0) return true;
            if (s.ThanksQueue.Exists(t => !t.Mailed)) return true;
            if (s.Glass != null && s.Glass.Ordered != null) return true;
            if (s.Orders["E01"] == OrderStage.Delivered && !s.AdaPostcardSent) return true;
            if (NextUnarrived(s, c) != null && (s.Glass == null || s.Glass.Guarded.Count == 0)) return true;
            return IsFreeDay(s, c);
        }

        /// <summary>
        /// Estados incoerentes, na ordem do HTML: os da casa (NV.incoerencias) e os da galeria (embrulho L23992; "mesa ocupada"
        /// só vale para a prancha ainda sem painel, L24102).
        /// </summary>
        public static List<Incoherence> Incoherences(GameState s, IGameContent c)
        {
            var list = new List<Incoherence>();
            var guarded = s.Glass != null ? s.Glass.Guarded : new List<string>();

            foreach (var e in c.OrderSequence)
                if (s.Orders[e] == OrderStage.Letter && !guarded.Contains(e) && !s.Mail.Exists(m => m.Kind == MailKind.Order && m.OrderId == e))
                    list.Add(new Incoherence(IncoherenceKind.OrphanLetter, e));
            foreach (var e in guarded)
                if (s.Orders[e] != OrderStage.Letter) list.Add(new Incoherence(IncoherenceKind.GuardedButAccepted, e));
            foreach (var m in s.Mail)
                if (m.Kind == MailKind.Order && s.Orders[m.OrderId] != OrderStage.Letter) list.Add(new Incoherence(IncoherenceKind.StaleMail, m.OrderId));
            foreach (var e in c.OrderSequence)
                if (IsInProduction(s.Orders[e]) && e != s.CurrentOrder) list.Add(new Incoherence(IncoherenceKind.AcceptedOrphan, e));
            if (!string.IsNullOrEmpty(s.CurrentOrder))
            {
                if (s.Orders[s.CurrentOrder] == OrderStage.Delivered) list.Add(new Incoherence(IncoherenceKind.CurrentDelivered));
                else if (!IsInProduction(s.Orders[s.CurrentOrder])) list.Add(new Incoherence(IncoherenceKind.CurrentWithoutStage));
            }
            else if (s.Accepted) list.Add(new Incoherence(IncoherenceKind.AcceptedWithoutCurrent));

            var board = s.ActiveBoard;
            if (board != null && !c.HasStainedGlass(board.StainedGlass)) list.Add(new Incoherence(IncoherenceKind.BoardWithoutStainedGlass));
            if (board != null && s.Panels == PanelsLocation.Table && board.Stage == BoardStage.Card) list.Add(new Incoherence(IncoherenceKind.BoardOnBusyTable));
            if (s.Beat.HasValue && s.Beat.Value >= 2 && !s.GalleryUnlocked) list.Add(new Incoherence(IncoherenceKind.GalleryUnlockLate));
            if (!s.Beat.HasValue) list.Add(new Incoherence(IncoherenceKind.MissingBeat));
            return list;
        }

        /// <summary>Todas as encomendas da demo entregues. HTML: NV.allDone.</summary>
        public static bool AllDelivered(GameState s, IGameContent c)
        {
            foreach (var e in c.OrderSequence) if (s.Orders[e] != OrderStage.Delivered) return false;
            return true;
        }

        /// <summary>A próxima encomenda que ainda não chegou. HTML: NV.nextUnarrived.</summary>
        public static string NextUnarrived(GameState s, IGameContent c)
        {
            foreach (var e in c.OrderSequence) if (!s.Orders.Has(e)) return e;
            return null;
        }

        /// <summary>
        /// Com a lata curta, dá para mostrar a pasta de Bath: ela está aberta, há um desenho já montado e nenhuma obra de
        /// encomenda pronta na mesa. HTML: NV.galMostrarOk.
        /// </summary>
        public static bool CanPointToGallery(GameState s, IGameContent c) =>
            s.GalleryUnlocked && BuiltDesigns(s, c).Count > 0 && !(s.CurrentOrder != null && s.Built && s.Panels == PanelsLocation.Table);

        /// <summary>
        /// Desenhos já montados pela Ada: encomendas entregues ou montadas (ou a atual, montada) e os vendidos em Bath.
        /// HTML: NV.vidMontados (a bancada livre conta pelos desenhos que estrearam na galeria).
        /// </summary>
        public static List<string> BuiltDesigns(GameState s, IGameContent c)
        {
            var designs = new List<string>();
            foreach (var e in c.OrderSequence)
            {
                var st = s.Orders[e];
                if (st == OrderStage.Delivered || st == OrderStage.Built || (e == s.CurrentOrder && s.Built))
                    designs.Add(c.OrderStainedGlass(e));
            }
            foreach (var v in s.GalleryShownDesigns) if (!designs.Contains(v)) designs.Add(v);
            foreach (var v in s.GalleryCuts.Keys) if (!designs.Contains(v)) designs.Add(v);
            return designs;
        }

        /// <summary>Hoje é dia livre na agenda. HTML: NV.livreHoje.</summary>
        public static bool IsFreeDay(GameState s, IGameContent c)
        {
            var beat = s.Beat.GetValueOrDefault();
            var b = c.Agenda[beat < c.Agenda.Count ? beat : c.Agenda.Count - 1];
            return b.Type == BeatType.Free;
        }

        /// <summary>A 1ª carta guardada que ainda é carta (HTML: NV.saida chama vidLimpaGuard antes de ler).</summary>
        private static string FirstGuardedLetter(GameState s)
        {
            if (s.Glass == null) return null;
            foreach (var e in s.Glass.Guarded) if (s.Orders[e] == OrderStage.Letter) return e;
            return null;
        }

        private static bool IsInProduction(OrderStage st) => st == OrderStage.Accepted || st == OrderStage.Measured || st == OrderStage.Built;
    }
}
