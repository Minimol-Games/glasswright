namespace Glasswright.Core.State
{
    /// <summary>E13 · um recorte da Gazeta guardado no caderno (HTML: flags.gwT7.recortes).</summary>
    public sealed class GazetteCutting
    {
        /// <summary>O título que a notícia deu, pelo índice dele (HTML: n − 1).</summary>
        public int TitleIndex { get; set; }

        /// <summary>A encomenda da gravura.</summary>
        public string OrderId { get; set; }

        /// <summary>O dia em que o jornal saiu.</summary>
        public int Day { get; set; }
    }
}
