namespace Glasswright.UI.Paper
{
    /// <summary>A carta aberta na folha da direita; o que é null não aparece (HTML: pgCar, 96f34483).</summary>
    public sealed class NotebookLetterSheet
    {
        /// <summary>"Carta 1 de 5".</summary>
        public string Caption { get; set; }

        /// <summary>O local e a data.</summary>
        public string Place { get; set; }

        public string Greeting { get; set; }

        /// <summary>O texto, um parágrafo por linha.</summary>
        public string Body { get; set; }

        public string Signature { get; set; }
        public string Footer { get; set; }

        /// <summary>A encomenda da carta, ou null.</summary>
        public string OrderId { get; set; }

        /// <summary>"Ver a encomenda", ou null sem encomenda.</summary>
        public string OrderButton { get; set; }

        /// <summary>"1 / 5".</summary>
        public string Position { get; set; }
    }
}
