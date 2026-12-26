namespace Glasswright.Core.House
{
    /// <summary>E09 · o vidro da prancha escolhida na pasta (HTML: vidH, em pastaVestir).</summary>
    public enum FolderGlass
    {
        /// <summary>O jogo não conta o vidro.</summary>
        NotCounted,
        Enough,

        /// <summary>Falta, e o pedido rápido ainda não abriu.</summary>
        BuyAtTheShop,

        /// <summary>Falta, e os xelins da lata não pagam.</summary>
        TooExpensive,

        /// <summary>Falta, e dá para pedir daqui.</summary>
        CanOrder,
    }
}
