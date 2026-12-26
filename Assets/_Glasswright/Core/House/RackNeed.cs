namespace Glasswright.Core.House
{
    /// <summary>E03 · o que a encomenda aberta pede de uma família, na coluna do registro (HTML: P.pede_*).</summary>
    public enum RackNeed
    {
        /// <summary>A encomenda não usa a família ("—").</summary>
        None,

        /// <summary>Falta vidro, mesmo contando o que vem.</summary>
        Missing,

        /// <summary>Dá com o que vem na charrete.</summary>
        WithTheCart,

        /// <summary>Há na estante.</summary>
        OnTheRack,
    }
}
