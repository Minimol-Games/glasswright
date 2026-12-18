namespace Glasswright.Core.House
{
    /// <summary>
    /// A lata de xelins da loja (C01): quantas moedas a pilha mostra pelo saldo. HTML: lataSync (CASA-04),
    /// <c>m = n &lt;= 0 ? 0 : n &lt; 40 ? 5 : n &lt; 120 ? 11 : 18</c>.
    /// </summary>
    public static class CoinTin
    {
        /// <summary>Moedas que a lata comporta (a pilha cheia).</summary>
        public const int MaxCoins = 18;

        public static int VisibleCoins(int coins) => coins <= 0 ? 0 : coins < 40 ? 5 : coins < 120 ? 11 : MaxCoins;
    }
}
