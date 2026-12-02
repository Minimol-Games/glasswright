namespace Glasswright.Core.Flow
{
    /// <summary>
    /// Um estado incoerente, causa de soft lock, que o auto-reparo sabe consertar (HTML: NV.incoerencias(), "tipo:encomenda").
    /// </summary>
    public readonly struct Incoherence
    {
        public Incoherence(IncoherenceKind kind, string orderId = null)
        {
            Kind = kind;
            OrderId = orderId;
        }

        public IncoherenceKind Kind { get; }

        /// <summary>Encomenda envolvida, quando há.</summary>
        public string OrderId { get; }

        public override string ToString() => OrderId == null ? Kind.ToString() : Kind + ":" + OrderId;
    }
}
