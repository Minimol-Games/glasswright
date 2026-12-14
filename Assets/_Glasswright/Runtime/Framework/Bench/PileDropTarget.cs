namespace Glasswright.Framework.Bench
{
    /// <summary>D08 · onde as peças na mão cairiam no trilho de montes (HTML: alvoSob).</summary>
    public readonly struct PileDropTarget
    {
        public PileDropTarget(PileDropKind kind, string pileId = null)
        {
            Kind = kind;
            PileId = pileId;
        }

        public PileDropKind Kind { get; }

        /// <summary>O monte, em <see cref="PileDropKind.Pile"/>.</summary>
        public string PileId { get; }

        public static PileDropTarget None => default;
    }
}
