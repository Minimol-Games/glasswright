using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C17 · o gabinete do gramofone: a divisória N.º n guarda o disco N.º n do catálogo e o disco da casa (0) fica na capa
    /// ao lado. HTML: GWL8slotTx e NV.discoCont.
    /// </summary>
    public static class RecordCabinet
    {
        public static RecordSlotKind Slot(GameState s, IGameContent c, string recordId)
        {
            if (RecordsFlow.Owns(s, recordId)) return RecordSlotKind.Owned;
            if (ArrivalDay(s, recordId) != null) return RecordSlotKind.OnTheWay;
            return c.RecordForSale(recordId) ? RecordSlotKind.Vacant : RecordSlotKind.NotInDemo;
        }

        /// <summary>O dia em que o disco pedido chega, ou null sem pedido.</summary>
        public static int? ArrivalDay(GameState s, string recordId) =>
            s.OrderedRecords.Find(o => o.RecordId == recordId)?.ArrivalDay;

        /// <summary>Discos do catálogo no gabinete, sem contar o da casa.</summary>
        public static int CatalogCount(GameState s)
        {
            // Sem LINQ: as conquistas (D11) perguntam a cada quadro.
            var count = 0;
            foreach (var id in s.OwnedRecords)
                if (id != RecordsFlow.HouseRecord) count++;
            return count;
        }

        /// <summary>Todos os discos que a demo vende já estão no gabinete.</summary>
        public static bool IsFull(GameState s, IGameContent c) => CatalogCount(s) >= c.Records.Count(c.RecordForSale);
    }
}
