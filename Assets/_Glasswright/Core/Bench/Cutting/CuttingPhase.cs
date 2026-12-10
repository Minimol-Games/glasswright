namespace Glasswright.Core.Bench.Cutting
{
    /// <summary>D02 · o passo da mesa de corte na cor da vez (HTML: st.fase).</summary>
    public enum CuttingPhase
    {
        /// <summary>Escolher a folha da cor (HTML: escolher).</summary>
        Choose,

        /// <summary>O cortador de roda risca os moldes (HTML: risco).</summary>
        Scoring,

        /// <summary>Riscado, um instante antes de destacar (HTML: riscado).</summary>
        Scored,

        /// <summary>As peças destacam e caem no monte (HTML: queda).</summary>
        Breaking,

        /// <summary>Todas as cores cortadas: falta levar para a bancada (HTML: pronto).</summary>
        Done,
    }
}
