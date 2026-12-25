namespace Glasswright.Core.Counter
{
    /// <summary>Uma fala do Sr. Hale, com a peça de que ele fala quando há uma.</summary>
    public readonly struct HaleSpeech
    {
        public HaleSpeech(HaleLine line, HaleFace face = HaleFace.Neutral, int sheet = -1, double squareMeters = 0, string toolId = null)
        {
            Line = line;
            Face = face;
            Sheet = sheet;
            SquareMeters = squareMeters;
            ToolId = toolId;
        }

        public HaleLine Line { get; }

        public HaleFace Face { get; }

        /// <summary>A folha anotada; −1 nas outras falas.</summary>
        public int Sheet { get; }

        /// <summary>O total anotado dessa folha.</summary>
        public double SquareMeters { get; }

        /// <summary>A ferramenta anotada; null nas outras falas.</summary>
        public string ToolId { get; }
    }
}
