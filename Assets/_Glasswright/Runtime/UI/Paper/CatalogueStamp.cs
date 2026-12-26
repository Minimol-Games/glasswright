namespace Glasswright.UI.Paper
{
    /// <summary>O carimbo de um disco no catálogo (E04; HTML: .stamp).</summary>
    public sealed class CatalogueStamp
    {
        public CatalogueStamp(string text, CatalogueStampInk ink)
        {
            Text = text;
            Ink = ink;
        }

        public string Text { get; }

        public CatalogueStampInk Ink { get; }
    }
}
