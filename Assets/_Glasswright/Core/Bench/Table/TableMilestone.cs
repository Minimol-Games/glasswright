namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D10 · o marco que um encaixe alcançou no montar (HTML: is, M5). Só a borda e a metade escrevem na mesa; o quarto e
    /// os três quartos só marcam.
    /// </summary>
    public enum TableMilestone
    {
        /// <summary>Nenhum marco neste encaixe.</summary>
        None,

        /// <summary>Todas as peças de borda no lugar (HTML: M5.borda, "Borda completa").</summary>
        Border,

        /// <summary>Um quarto das peças soltas no lugar (HTML: M5.q25).</summary>
        Quarter,

        /// <summary>Metade das peças soltas no lugar (HTML: M5.q50, "Metade").</summary>
        Half,

        /// <summary>Três quartos das peças soltas no lugar (HTML: M5.q75).</summary>
        ThreeQuarters,
    }
}
