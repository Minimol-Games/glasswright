using UnityEngine;

namespace Glasswright.UI.Paper
{
    /// <summary>Um disco na página do catálogo (E04; HTML: .dr).</summary>
    public sealed class CatalogueRow
    {
        public string RecordId;
        public string Number;
        public string Title;
        public string Players;
        public Color Label;

        /// <summary>O preço, ou null quando há carimbo.</summary>
        public string Price;

        public CatalogueStamp Stamp;
        public bool Selected;
        public bool Focused;

        /// <summary>Fora da demo.</summary>
        public bool Faded;
    }
}
