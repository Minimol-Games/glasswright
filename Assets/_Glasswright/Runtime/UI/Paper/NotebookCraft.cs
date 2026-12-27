using System.Collections.Generic;

namespace Glasswright.UI.Paper
{
    /// <summary>Tudo o que a aba Ofício escreve, já na língua do jogador (HTML: SCR.cad pgOfi).</summary>
    public sealed class NotebookCraft
    {
        public string Heading { get; set; }
        public string LedgerHeading { get; set; }
        public string ColumnDay { get; set; }
        public string ColumnReason { get; set; }
        public string ColumnAmount { get; set; }
        public string ColumnBalance { get; set; }

        /// <summary>Quantas linhas ficam nas folhas de trás, ou null.</summary>
        public string Older { get; set; }

        public List<NotebookLedgerRow> Ledger { get; } = new List<NotebookLedgerRow>();

        /// <summary>O texto do livro sem nenhuma linha.</summary>
        public string LedgerEmpty { get; set; }

        /// <summary>"Na lata: 30 xelins", com a quantia em destaque.</summary>
        public string Tin { get; set; }

        /// <summary>"Nome na cidade", ou null no modo sem conta de vidro.</summary>
        public string TitleHeading { get; set; }

        /// <summary>Uma roseta por título da cidade: já alcançado ou não.</summary>
        public List<bool> Rosettes { get; } = new List<bool>();

        /// <summary>O título de agora e o próximo.</summary>
        public string TitleLine { get; set; }

        /// <summary>"Recortes da Gazeta", ou null sem nenhum.</summary>
        public string CuttingsHeading { get; set; }

        /// <summary>A manchete e a data de cada recorte (E13).</summary>
        public List<KeyValuePair<string, string>> Cuttings { get; } = new List<KeyValuePair<string, string>>();

        /// <summary>O nome do jornal, no alto de cada recorte.</summary>
        public string GazetteName { get; set; }

        public string WindowsHeading { get; set; }
        public string WindowsCount { get; set; }
        public List<NotebookWindowThumb> Windows { get; } = new List<NotebookWindowThumb>();
        public string LessonsHeading { get; set; }

        /// <summary>A encomenda e o que ela ensinou.</summary>
        public List<KeyValuePair<string, string>> Lessons { get; } = new List<KeyValuePair<string, string>>();

        public string LessonsEmpty { get; set; }
    }
}
