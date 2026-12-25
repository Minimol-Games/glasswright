namespace Glasswright.UI.Paper
{
    /// <summary>Uma linha do caderno: o sinal, o título, a linha de baixo e o valor à direita (HTML: .row9).</summary>
    public readonly struct NotebookRow
    {
        public NotebookRow(NotebookIcon icon, string title, string line, string right = null, string id = null)
        {
            Icon = icon;
            Title = title;
            Line = line;
            Right = right;
            Id = id;
        }

        public NotebookIcon Icon { get; }
        public string Title { get; }
        public string Line { get; }
        public string Right { get; }

        /// <summary>A encomenda da linha, ou null.</summary>
        public string Id { get; }
    }
}
