namespace Glasswright.UI.Paper
{
    /// <summary>E09 · um tamanho da pasta.</summary>
    public sealed class GalleryFolderSizeChip
    {
        public string Pieces { get; set; }

        /// <summary>Quanto Bath paga; null no fechado.</summary>
        public string Price { get; set; }

        public bool Open { get; set; }
        public bool Selected { get; set; }
        public bool Giant { get; set; }

        /// <summary>O que falta para abrir; null no aberto.</summary>
        public string Tip { get; set; }
    }
}
