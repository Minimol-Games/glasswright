using System.Collections.Generic;

namespace Glasswright.UI.Paper
{
    /// <summary>E06 · tudo que a estante de pranchas mostra, com os textos prontos.</summary>
    public sealed class BoardShelfPage
    {
        public string Close;
        public string Title;
        public string Subtitle;
        public string Coins;
        public string CoinsUnit;
        public string InTheTin;

        public readonly List<BoardShelfCard> Cards = new List<BoardShelfCard>();

        public int Selected;

        /// <summary>Por que a escolhida não foi à mesa, ou null.</summary>
        public string Message;

        /// <summary>A linha das teclas: os glifos e o que fazem.</summary>
        public readonly List<KeyValuePair<string[], string>> Hints = new List<KeyValuePair<string[], string>>();
    }
}
