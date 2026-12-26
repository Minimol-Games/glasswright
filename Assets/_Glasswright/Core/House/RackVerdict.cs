namespace Glasswright.Core.House
{
    /// <summary>E03 · a conclusão do registro sobre a encomenda aberta (HTML: P.veredito_*).</summary>
    public enum RackVerdict
    {
        /// <summary>Nenhuma encomenda espera vidro.</summary>
        NoLetter,

        /// <summary>No modo relaxado o vidro vem com a carta.</summary>
        GlassComesWithTheLetter,

        /// <summary>Falta vidro.</summary>
        Missing,

        /// <summary>O que falta vem na charrete.</summary>
        OnTheWay,

        /// <summary>Há vidro para tudo.</summary>
        Enough,
    }
}
