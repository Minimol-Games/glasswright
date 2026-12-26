using Glasswright.Core.House;
using UnityEngine;

namespace Glasswright.UI.Paper
{
    /// <summary>Uma divisória do gabinete ao lado do catálogo (E04; HTML: .sl).</summary>
    public sealed class CatalogueSlot
    {
        public string RecordId;
        public RecordSlotKind Kind;
        public string Number;

        /// <summary>O título, só no disco da casa.</summary>
        public string Title;

        /// <summary>Quando chega, só no disco a caminho.</summary>
        public string Date;

        public Color Label;
        public bool Playing;
        public bool Focused;
    }
}
