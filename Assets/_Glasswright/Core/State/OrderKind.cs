namespace Glasswright.Core.State
{
    /// <summary>Como a encomenda chegou (HTML: de.kind; NV.postal).</summary>
    public enum OrderKind
    {
        None = 0,

        /// <summary>Presencial, com visita e instalação ("cidade": E01, E02, E05).</summary>
        City,

        /// <summary>Por carta, despachada pela charrete ("carta": E03, E06, E09).</summary>
        Letter,
    }
}
