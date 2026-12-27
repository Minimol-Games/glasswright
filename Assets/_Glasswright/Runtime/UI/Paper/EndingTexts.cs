namespace Glasswright.UI.Paper
{
    /// <summary>B18, E13 · os textos fixos das três páginas do fim da demo.</summary>
    public sealed class EndingTexts
    {
        public string PostcardHeader { get; set; }
        public string PostcardPlace { get; set; }
        public string PostcardBody { get; set; }
        public string PostcardSignature { get; set; }
        public string Postmark { get; set; }
        public string PostcardAddress { get; set; }
        public string PostcardButton { get; set; }

        public string FinaleHeading { get; set; }
        public string FinalePhrase { get; set; }

        /// <summary>"Segure {0} para pular", com a tecla no lugar do {0}.</summary>
        public string FinaleSkip { get; set; }

        public string Thanks { get; set; }
        public string FullGameHeading { get; set; }

        /// <summary>Uma linha por item.</summary>
        public string FullGameItems { get; set; }

        public string FreeModeButton { get; set; }
        public string WorkshopButton { get; set; }
    }
}
