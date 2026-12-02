using System.Collections.Generic;

namespace Glasswright.Core.State
{
    /// <summary>Etapas por encomenda na ordem em que chegaram (HTML: o objeto de.o, cuja ordem aparece na tela).</summary>
    public sealed class OrderedStages
    {
        private readonly List<string> _ids = new List<string>();
        private readonly Dictionary<string, OrderStage> _stages = new Dictionary<string, OrderStage>();

        public IReadOnlyList<string> Ids => _ids;

        public OrderStage this[string orderId]
        {
            get => _stages.TryGetValue(orderId, out var s) ? s : OrderStage.NotArrived;
            set
            {
                if (!_stages.ContainsKey(orderId)) _ids.Add(orderId);
                _stages[orderId] = value;
            }
        }

        public bool Has(string orderId) => _stages.ContainsKey(orderId);
    }
}
