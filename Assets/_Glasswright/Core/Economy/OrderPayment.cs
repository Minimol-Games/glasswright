namespace Glasswright.Core.Economy
{
    /// <summary>Pagamento de uma encomenda, com as partes do recibo. As partes sempre somam o total.</summary>
    public readonly struct OrderPayment
    {
        public OrderPayment(int total, int letter, int pieces, int dirty, int level, int pieceCount)
        {
            Total = total;
            Letter = letter;
            Pieces = pieces;
            Dirty = dirty;
            Level = level;
            PieceCount = pieceCount;
        }

        public int Total { get; }

        /// <summary>Parte fixa da carta.</summary>
        public int Letter { get; }

        /// <summary>Parte das peças, já com o ajuste do arredondamento do total.</summary>
        public int Pieces { get; }

        /// <summary>Parte das folhas sujas.</summary>
        public int Dirty { get; }

        /// <summary>Parte do nível.</summary>
        public int Level { get; }

        /// <summary>Número de peças usado na conta.</summary>
        public int PieceCount { get; }
    }
}
