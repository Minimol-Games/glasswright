using System.Collections.Generic;
using Glasswright.Core.House;

namespace Glasswright.UI.Paper
{
    /// <summary>E03 · tudo que o registro da estante mostra, com os textos prontos. Null esconde.</summary>
    public sealed class RackPage
    {
        public string Close;
        public string Title;
        public string Subtitle;
        public string Coins;
        public string CoinsUnit;
        public string InTheTin;

        /// <summary>A linha embaixo da estante: quanto vale uma folha.</summary>
        public string ShelfNote;

        public string Heading;
        public string SheetTitle;
        public string AdaNote;
        public string ColumnFamily;
        public string ColumnStock;
        public string ColumnComing;
        public string ColumnNeed;

        public readonly List<RackRow> Rows = new List<RackRow>();

        /// <summary>A família escolhida no catálogo do Sr. Hale.</summary>
        public string CatalogueHeading;

        /// <summary>As folhas da família: o índice da folha e o nome.</summary>
        public readonly List<KeyValuePair<int, string>> Catalogue = new List<KeyValuePair<int, string>>();

        public string OrderHeading;
        public string Verdict;
        public RackVerdict VerdictKind;
        public string Arrived;

        /// <summary>O botão da Glass Co., ou null fechada.</summary>
        public string ShopButton;
        public string FootNote;
        public string Offcuts;

        /// <summary>O bilhete da galeria, ou null.</summary>
        public string NoteTitle;
        public string NoteText;
        public string NoteButton;

        /// <summary>A linha das teclas: os glifos e o que fazem.</summary>
        public readonly List<KeyValuePair<string[], string>> Hints = new List<KeyValuePair<string[], string>>();
    }
}
