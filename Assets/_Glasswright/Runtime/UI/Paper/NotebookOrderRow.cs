namespace Glasswright.UI.Paper
{
    /// <summary>Uma encomenda na lista da aba Encomendas (HTML: pgEnc, .row9).</summary>
    public readonly struct NotebookOrderRow
    {
        public NotebookOrderRow(string id, string title, string line, string right, NotebookStamp stamp)
        {
            Id = id;
            Title = title;
            Line = line;
            Right = right;
            Stamp = stamp;
        }

        public string Id { get; }
        public string Title { get; }

        /// <summary>O cliente e o lugar.</summary>
        public string Line { get; }

        /// <summary>O passo em que está, ou o texto do carimbo.</summary>
        public string Right { get; }

        public NotebookStamp Stamp { get; }
    }
}
