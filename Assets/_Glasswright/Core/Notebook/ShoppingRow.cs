namespace Glasswright.Core.Notebook
{
    /// <summary>Uma cor da lista de vidro (HTML: colaDe, rows).</summary>
    public readonly struct ShoppingRow
    {
        public ShoppingRow(string family, double need, double have, double missing, ShoppingStatus status, int cost)
        {
            Family = family;
            Need = need;
            Have = have;
            Missing = missing;
            Status = status;
            Cost = cost;
        }

        public string Family { get; }

        /// <summary>m² que a janela pede.</summary>
        public double Need { get; }

        /// <summary>m² na estante, até o que a janela pede.</summary>
        public double Have { get; }

        /// <summary>m² ainda por comprar (HTML: resto).</summary>
        public double Missing { get; }

        public ShoppingStatus Status { get; }

        /// <summary>Preço no balcão do que falta.</summary>
        public int Cost { get; }
    }
}
