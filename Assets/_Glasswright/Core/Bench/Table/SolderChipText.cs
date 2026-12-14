namespace Glasswright.Core.Bench.Table
{
    /// <summary>D06 · o que diz um chip da solda (HTML: _gwChip, o texto e a nota q).</summary>
    public enum SolderChipText
    {
        /// <summary>O aperto fora das juntas (HTML: "o ferro vai nas junções marcadas", info).</summary>
        Joints,

        /// <summary>O toque curto (HTML: "segure, não é clique", info).</summary>
        Hold,

        /// <summary>Pouca solda (HTML: "pouca solda · segure mais", pouca).</summary>
        Little,

        /// <summary>Escorreu (HTML: "escorreu · solte antes", escorreu).</summary>
        Runny,

        /// <summary>A gota limpa (HTML: "✓ limpa", limpa).</summary>
        Clean,

        /// <summary>A gota boa (HTML: "boa", boa).</summary>
        Good,
    }
}
