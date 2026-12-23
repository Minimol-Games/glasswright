namespace Glasswright.Core.House
{
    /// <summary>O aviso de vidro que se soma à legenda do aceite (C11, B06). HTML: NV.vidAvisoAceite.</summary>
    public enum AcceptGlassNote
    {
        /// <summary>Tem vidro, ou a encomenda que espera vidro é outra.</summary>
        None,

        /// <summary>Falta vidro e a Glass Co. está aberta (12785023).</summary>
        ShortBuyAtTheGlassCo,

        /// <summary>Falta vidro e a Glass Co. está fechada: diz por quê (7ba13645 + NV.lojaMotivo).</summary>
        ShortGlassCoClosed,
    }
}
