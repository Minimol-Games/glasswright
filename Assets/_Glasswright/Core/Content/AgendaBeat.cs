namespace Glasswright.Core.Content
{
    /// <summary>Uma batida da agenda (HTML: item de NV.AGENDA).</summary>
    public readonly struct AgendaBeat
    {
        public AgendaBeat(BeatType type, string orderId, int skip)
        {
            Type = type;
            OrderId = orderId;
            Skip = skip;
        }

        public BeatType Type { get; }

        /// <summary>Encomenda da batida de história (e).</summary>
        public string OrderId { get; }

        /// <summary>Quantos dias a virada avança (s).</summary>
        public int Skip { get; }
    }
}
