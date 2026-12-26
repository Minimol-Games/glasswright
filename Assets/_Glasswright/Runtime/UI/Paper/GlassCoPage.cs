using System.Collections.Generic;
using Glasswright.Core.Counter;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E02 · tudo o que o balcão da Glass Co. mostra num instante, já na língua do jogo. Texto null some da tela
    /// (HTML: SCR.loja draw).
    /// </summary>
    public sealed class GlassCoPage
    {
        // O alto da tela.
        public string Close, Title, Subtitle, Coins, CoinsUnit, InTheTin;

        // A prateleira, o gaveteiro e o cartaz das entregas.
        public readonly List<GlassCoBay> Bays = new List<GlassCoBay>();
        public string ToolsHeading;
        public readonly List<GlassCoDrawer> Drawers = new List<GlassCoDrawer>();
        public string SignHeading, SignGlass, SignTools;

        // A lista presa no canto. Boa: nada mais falta anotar.
        public string ListHeading, ListTitle, ListSubtitle, ListFoot;
        public bool ListFootGood, ListCanTick;
        public readonly List<GlassCoRow> List = new List<GlassCoRow>();

        // A fala do Sr. Hale.
        public string Speech, Speaker, SpeakerMore;
        public HaleFace Face;
        public bool HasMoreToSay;

        // A bandeja: a folha com a quantidade, ou a ferramenta com a figura.
        public int TraySheet = -1, TrayTool = -1, TrayTenths;
        public string TrayHeading, TrayName, TrayNote, TrayDetail, TrayTotal, TrayButton;
        public bool TrayEnabled, TrayCrossesOut;
        public string[] TrayCaptions = new string[0];

        // O livro de pedidos.
        public string BookHeading, BookEmpty, BookNote, BookGallery, BookGalleryButton;
        public bool BookFocused, BookShort;
        public int BookFirstLine;
        public readonly List<GlassCoRow> Book = new List<GlassCoRow>();
        public readonly List<GlassCoRow> Totals = new List<GlassCoRow>();

        // O recibo, por cima do livro.
        public string Stamp, PaidTotal, PaidGlass, PaidTools, PaidItems, Signature;

        // A sineta.
        public string Bell, BellNote;
        public bool BellEnabled;

        // A pergunta da saída.
        public bool Asking;
        public string AskHeading, AskTitle, AskText, AskPay, AskLeave;
        public bool AskPayEnabled, AskLeaveFocused;

        /// <summary>A linha das teclas: os glifos (ids do <see cref="GlassCoView"/>) e o que fazem.</summary>
        public readonly List<KeyValuePair<string[], string>> Hints = new List<KeyValuePair<string[], string>>();
    }
}
