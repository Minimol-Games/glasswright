using System.Collections.Generic;

namespace Glasswright.Core.House
{
    /// <summary>
    /// A previsão de virar a folha: o tipo, a frase, o que chega amanhã cedo (<see cref="Items"/>), o que vem depois
    /// (<see cref="Later"/>, "A caminho: …") e se algo fica na mesa (acrescimo_mesa). HTML: NV.virarPrev.
    /// </summary>
    public sealed class DayTurnPreview
    {
        public DayTurnPreview(DayTurnKind kind, DayTurnMessage message, IReadOnlyList<ArrivingItem> items,
            IReadOnlyList<ArrivingItem> later, bool onTheTable, string orderId)
        {
            Kind = kind;
            Message = message;
            Items = items;
            Later = later;
            OnTheTable = onTheTable;
            OrderId = orderId;
        }

        public DayTurnKind Kind { get; }
        public DayTurnMessage Message { get; }
        public IReadOnlyList<ArrivingItem> Items { get; }
        public IReadOnlyList<ArrivingItem> Later { get; }
        public bool OnTheTable { get; }

        /// <summary>A encomenda aberta (o cliente e a etapa de "nada").</summary>
        public string OrderId { get; }
    }
}
