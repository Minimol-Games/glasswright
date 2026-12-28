namespace Glasswright.Core.House
{
    /// <summary>Como o caixote aparece no pátio (C03, C15).</summary>
    public enum CratePlace
    {
        /// <summary>Aberto no chão, com a tampa ao lado (HTML: We.layout).</summary>
        Open = 0,

        /// <summary>Fechado no chão, à espera da charrete.</summary>
        Closed,

        /// <summary>Fechado na charrete (HTML: xt.cartG.attach(xt.crate)).</summary>
        OnCart,

        /// <summary>Saiu pelo portão com o Sr. Tobin.</summary>
        Gone,
    }
}
