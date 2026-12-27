namespace Glasswright.Core.Flow
{
    /// <summary>E13 · a Gazeta de Merrowby que espera a manhã (HTML: GW94.gzDados).</summary>
    public readonly struct GazetteIssue
    {
        public GazetteIssue(int titleIndex, string orderId)
        {
            TitleIndex = titleIndex;
            OrderId = orderId;
        }

        public int TitleIndex { get; }

        /// <summary>A encomenda da gravura; null se nada foi entregue.</summary>
        public string OrderId { get; }
    }
}
