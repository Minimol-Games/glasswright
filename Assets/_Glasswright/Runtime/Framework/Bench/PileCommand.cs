namespace Glasswright.Framework.Bench
{
    /// <summary>D08 · um pedido do trilho de montes: o que fazer, com qual monte e o dado que ele leva.</summary>
    public readonly struct PileCommand
    {
        public PileCommand(PileCommandKind kind, string pileId = null, string text = null, string target = null)
        {
            Kind = kind;
            PileId = pileId;
            Text = text;
            Target = target;
        }

        public PileCommandKind Kind { get; }

        /// <summary>O id do monte (HTML: monte.id); null em <see cref="PileCommandKind.New"/> e no ReturnAll.</summary>
        public string PileId { get; }

        /// <summary>O nome novo (Rename) ou a cor em hex (Paint).</summary>
        public string Text { get; }

        /// <summary>O monte que recebe as peças (Merge).</summary>
        public string Target { get; }
    }
}
