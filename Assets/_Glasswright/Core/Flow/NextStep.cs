namespace Glasswright.Core.Flow
{
    /// <summary>O passo de agora e a encomenda a que ele se refere (HTML: NV.proximoPasso()).</summary>
    public readonly struct NextStep
    {
        public NextStep(NextStepKind kind, string orderId = null)
        {
            Kind = kind;
            OrderId = orderId;
        }

        public NextStepKind Kind { get; }

        /// <summary>Encomenda em produção, carta a abrir ou carta guardada; null nos passos da galeria e do dia.</summary>
        public string OrderId { get; }
    }
}
