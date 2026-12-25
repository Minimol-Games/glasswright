namespace Glasswright.UI.Paper
{
    /// <summary>Uma etiqueta de despacho em "Compras a caminho" (HTML: .tag, .tag.arrived).</summary>
    public readonly struct NotebookTag
    {
        public NotebookTag(string content, string line, bool arrived)
        {
            Content = content;
            Line = line;
            Arrived = arrived;
        }

        public string Content { get; }
        public string Line { get; }
        public bool Arrived { get; }
    }
}
