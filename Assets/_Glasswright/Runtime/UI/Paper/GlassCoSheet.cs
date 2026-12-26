namespace Glasswright.UI.Paper
{
    /// <summary>Uma folha na prateleira da Glass Co. (E02; HTML: .sh).</summary>
    public sealed class GlassCoSheet
    {
        public GlassCoSheet(int sheet, int rackIndex, bool on, bool inBook)
        {
            Sheet = sheet;
            RackIndex = rackIndex;
            On = on;
            InBook = inBook;
        }

        /// <summary>O índice da folha, que dá a cor e a textura (<see cref="GlassSheetArt"/>).</summary>
        public int Sheet { get; }

        /// <summary>A posição na prateleira.</summary>
        public int RackIndex { get; }

        /// <summary>É a que está na bandeja.</summary>
        public bool On { get; }

        public bool InBook { get; }
    }
}
