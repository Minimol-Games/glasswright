using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// B13 · discos pelo catálogo por correspondência: pedir (até 3, pagando na hora), chegar no correio na data e abrir no
    /// gabinete. HTML: app.js L20812–20890.
    /// </summary>
    public static class RecordsFlow
    {
        /// <summary>O disco da casa, que a Ada já tem. HTML: discosInit (tem = ["oficina"]).</summary>
        public const string HouseRecord = "oficina";

        /// <summary>Dias de prazo do pedido, contados pela agenda. HTML: NV.DISCOPRAZO.</summary>
        public const int DeliveryDays = 2;

        /// <summary>Máximo de discos num cupom.</summary>
        public const int MaxPerOrder = 3;

        /// <summary>Garante o gabinete com o disco da casa em primeiro. HTML: NV.discosInit.</summary>
        public static void Init(GameState s)
        {
            if (!s.OwnedRecords.Contains(HouseRecord)) s.OwnedRecords.Insert(0, HouseRecord);
        }

        public static bool Owns(GameState s, string recordId) => s.OwnedRecords.Contains(recordId);

        /// <summary>
        /// Dia em que um pedido feito no dia d0 chega: anda a agenda batida a batida (somando o salto de cada uma) até passar
        /// do prazo. HTML: NV.discoChegaDia.
        /// </summary>
        public static int ArrivalDay(GameState s, IGameContent c, int orderDay)
        {
            var wanted = orderDay + DeliveryDays;
            var day = orderDay;
            var beat = s.Beat.GetValueOrDefault();
            for (var i = 0; i < 16; i++)
            {
                var b = c.Agenda[System.Math.Min(beat, c.Agenda.Count - 1)];
                day += b.Skip == 0 ? 1 : b.Skip;
                beat++;
                if (day >= wanted) return day;
            }
            return wanted;
        }

        /// <summary>Faz o pedido do cupom. HTML: NV.discoPedir.</summary>
        public static RecordOrderResult Order(GameState s, IGameContent c, IEnumerable<string> recordIds)
        {
            Init(s);
            var ids = recordIds.Distinct()
                .Where(id => c.RecordForSale(id) && !Owns(s, id) && !s.OrderedRecords.Exists(o => o.RecordId == id))
                .ToList();
            if (ids.Count == 0) return RecordOrderResult.Nothing;
            if (ids.Count > MaxPerOrder) return RecordOrderResult.TooMany;
            var sum = ids.Sum(c.RecordPrice);
            if (sum > s.Coins) return RecordOrderResult.NotEnoughCoins;

            s.Coins -= sum;
            LedgerFlow.Record(s, -sum, LedgerReason.Records, ids);
            var arrival = ArrivalDay(s, c, s.Day);
            foreach (var id in ids) s.OrderedRecords.Add(new RecordOrder { RecordId = id, ArrivalDay = arrival });
            return RecordOrderResult.Ordered;
        }

        /// <summary>Os discos com data de hoje vão para o correio (um item só). HTML: NV.discoChega, chamado ao avançar o dia.</summary>
        public static bool Arrive(GameState s)
        {
            var due = s.OrderedRecords.Where(o => !o.Mailed && o.ArrivalDay <= s.Day).ToList();
            if (due.Count == 0) return false;
            foreach (var o in due) o.Mailed = true;
            s.Mail.Add(new MailItem { Kind = MailKind.Record, OrderIds = new List<string>(), RecordIds = due.Select(o => o.RecordId).ToList() });
            s.MailDone = false;
            return true;
        }

        /// <summary>Abre o pacote: os discos entram no gabinete e o primeiro já toca. HTML: NV.discoAbrir.</summary>
        public static void Open(GameState s, IEnumerable<string> recordIds)
        {
            Init(s);
            var ids = recordIds.ToList();
            foreach (var id in ids) if (!Owns(s, id)) s.OwnedRecords.Add(id);
            s.OrderedRecords.RemoveAll(o => ids.Contains(o.RecordId));
            if (ids.Count == 0) return;
            s.RecordOnPlatter = ids[0];
            s.RecordPlaying = true;
        }
    }
}
