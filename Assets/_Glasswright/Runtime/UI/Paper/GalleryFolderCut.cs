namespace Glasswright.UI.Paper
{
    /// <summary>E09 · um corte do mostruário.</summary>
    public sealed class GalleryFolderCut
    {
        /// <summary>O id do corte, que escolhe o desenho no USS.</summary>
        public string Id { get; set; }

        public string Name { get; set; }
        public bool Open { get; set; }
        public bool Selected { get; set; }

        /// <summary>Por que está fechado; null no aberto.</summary>
        public string Tip { get; set; }
    }
}
