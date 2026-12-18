namespace Glasswright.Core.Bench.Table
{
    /// <summary>Um passo da barra de fases da mesa (HTML: .t06-fases, data-fase e p.t06.fases).</summary>
    public enum PhaseStep
    {
        /// <summary>Limpar as peças sujas (HTML: "preparar" com sujeira: p.t06.fases.limpar).</summary>
        Clean,

        /// <summary>Abrir a caixa da separação manual (HTML: "preparar" com monteManual: p.t06.fases.caixa).</summary>
        OpenBox,

        /// <summary>Montar (HTML: "montar").</summary>
        Assemble,

        /// <summary>Soldar, quando a solda é à mão (HTML: "soldar").</summary>
        Solder,

        /// <summary>Polir, quando há polimento (HTML: "polir", ftq_temPolir).</summary>
        Polish,
    }
}
