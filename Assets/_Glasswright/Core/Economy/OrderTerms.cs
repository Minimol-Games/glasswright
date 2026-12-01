namespace Glasswright.Core.Economy
{
    /// <summary>Os termos de uma encomenda que entram no pagamento (campos de M2 no HTML).</summary>
    public readonly struct OrderTerms
    {
        public OrderTerms(int letterCoins, int level, int dirtySheets, int partialPercent)
        {
            LetterCoins = letterCoins;
            Level = level;
            DirtySheets = dirtySheets;
            PartialPercent = partialPercent;
        }

        /// <summary>Moedas citadas na carta (M2.moedas); servem para estimar as peças.</summary>
        public int LetterCoins { get; }

        /// <summary>Nível da encomenda (M2.nivel); 0 conta como 1.</summary>
        public int Level { get; }

        /// <summary>Folhas sujas (M2.sujas).</summary>
        public int DirtySheets { get; }

        /// <summary>Restauro parcial em % (M2.parcial): peças já no lugar não são pagas.</summary>
        public int PartialPercent { get; }

        /// <summary>Os mesmos termos sem restauro parcial (f.pagamento sem peças usa parcial 0).</summary>
        public OrderTerms WithoutPartial() => new OrderTerms(LetterCoins, Level, DirtySheets, 0);
    }
}
