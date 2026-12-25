using Glasswright.Core.Flow;

namespace Glasswright.Core.Notebook
{
    /// <summary>O passo de agora na página Hoje (HTML: SCR.cad agora).</summary>
    public readonly struct TodayStep
    {
        public TodayStep(NextStepKind kind, string orderId, NotebookPlace place, int cost)
        {
            Kind = kind;
            OrderId = orderId;
            Place = place;
            Cost = cost;
        }

        public NextStepKind Kind { get; }

        /// <summary>A encomenda que dá nome ao bilhete, ou null.</summary>
        public string OrderId { get; }

        public NotebookPlace Place { get; }

        /// <summary>O preço do vidro, só em <see cref="NotebookPlace.OrderGlassHere"/>.</summary>
        public int Cost { get; }

        /// <summary>O passo é virar a folha (HTML: livre).</summary>
        public bool TurnsThePage => Kind == NextStepKind.TurnPage || Kind == NextStepKind.TurnPageCartBringsGlass;
    }
}
