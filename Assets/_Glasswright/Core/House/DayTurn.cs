using System;
using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// Virar a folha (C01, E12): se já pode, o que vem a caminho e a previsão da confirmação. HTML: NV.virarLiberado,
    /// NV.aCaminho, NV.cartaNova, NV.virarPrev.
    /// </summary>
    public static class DayTurn
    {
        /// <summary>A folha só vira depois da primeira entrega (HTML: NV.virarLiberado).</summary>
        public static bool Unlocked(GameState s)
        {
            if ((s.Beat ?? 0) >= 1 || s.Day > 1) return true;
            foreach (var id in s.Orders.Ids)
                if (s.Orders[id] == OrderStage.Delivered) return true;
            return false;
        }

        /// <summary>A encomenda aberta, ou null (HTML: aberta = de.cur e não entregue).</summary>
        public static string OpenOrder(GameState s) =>
            s.CurrentOrder != null && s.Orders[s.CurrentOrder] != OrderStage.Delivered ? s.CurrentOrder : null;

        /// <summary>
        /// O que vem a caminho e ainda não chegou, na ordem do HTML: vidro, pacote, discos por dia, vales (NV.aCaminho,
        /// sem os itens com chegou).
        /// </summary>
        public static List<ArrivingItem> Arriving(GameState s, IGameContent c)
        {
            var list = new List<ArrivingItem>();
            if (s.Glass?.Ordered != null && s.Glass.Ordered.Count > 0) list.Add(new ArrivingItem(ArrivingKind.Glass));
            if (s.Package.Count > 0) list.Add(new ArrivingItem(ArrivingKind.Package, s.Day + 1));
            var days = new SortedSet<int>();
            foreach (var r in s.OrderedRecords)
                if (!r.Mailed) days.Add(r.ArrivalDay);
            foreach (var d in days) list.Add(new ArrivingItem(ArrivingKind.Record, d));
            // HTML: "amanhã" só quando o dia seguinte não é pulado; senão a data (v8 R3 P2).
            var skip = Beat(s, c).Skip;
            foreach (var p in s.Pending)
                if (!p.Mailed && !p.RecordsOnly)
                    list.Add(new ArrivingItem(ArrivingKind.Payment, skip > 1 ? s.Day + skip : 0, p.OrderId, p.Gallery));
            return list;
        }

        /// <summary>Amanhã cedo o carteiro traz carta nova (HTML: NV.cartaNova).</summary>
        public static bool NewLetter(GameState s, IGameContent c)
        {
            var beat = s.Beat ?? 0;
            if (beat >= c.Agenda.Count - 1) return false;
            var b = c.Agenda[beat];
            return b.Type == BeatType.Free || b.Type == BeatType.Story && s.Orders[b.OrderId] == OrderStage.Delivered;
        }

        /// <summary>A previsão de virar a folha (HTML: NV.virarPrev).</summary>
        public static DayTurnPreview Preview(GameState s, IGameContent c)
        {
            var open = OpenOrder(s) != null;
            var b = Beat(s, c);
            var next = s.Day + (b.Type == BeatType.Free ||
                                b.Type == BeatType.Story && s.Orders[b.OrderId] == OrderStage.Delivered
                ? Math.Max(1, b.Skip) : 1);
            var items = new List<ArrivingItem>();
            var later = new List<ArrivingItem>();
            // v9.3.1 #3: o disco com data depois da próxima manhã vai em "A caminho".
            foreach (var q in Arriving(s, c))
                (q.Kind == ArrivingKind.Record && q.Day > next ? later : items).Add(q);
            var table = s.Panels == PanelsLocation.Table ||
                        s.ActiveBoard != null && (s.ActiveBoard.Stage == BoardStage.Card || s.ActiveBoard.Stage == BoardStage.Built);
            var order = open ? s.CurrentOrder : null;

            if (s.Mail.Count > 0) return new DayTurnPreview(DayTurnKind.Letters, DayTurnMessage.Letters, items, later, false, order);
            if (s.Glass?.Cargo != null && s.Glass.Cargo.Count > 0)
                return new DayTurnPreview(DayTurnKind.Cart, DayTurnMessage.Cart, items, later, false, order);
            if (open && items.Count == 0)
                return new DayTurnPreview(DayTurnKind.Nothing, DayTurnMessage.Nothing, items, later, table, order);
            DayTurnMessage msg;
            if (open) msg = DayTurnMessage.OnTheWay;
            else if (NewLetter(s, c)) msg = items.Count > 0 ? DayTurnMessage.NewLetterWithItems : DayTurnMessage.NewLetter;
            else msg = items.Count > 0 ? DayTurnMessage.OnTheWay : DayTurnMessage.NoLetter;
            return new DayTurnPreview(DayTurnKind.Ok, msg, items, later, table, order);
        }

        // HTML: NV.beatAtual, a batida de hoje (a última, depois do fim).
        private static AgendaBeat Beat(GameState s, IGameContent c) => c.Agenda[Math.Min(s.Beat ?? 0, c.Agenda.Count - 1)];
    }
}
