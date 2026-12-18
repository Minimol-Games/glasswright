namespace Glasswright.Core.Bench.Table
{
    /// <summary>A parte do montar que a barra de fases mostra (HTML: v.subfase()).</summary>
    public enum AssembleSub
    {
        /// <summary>Clássico e chumbo: só "Montar".</summary>
        None,

        /// <summary>Estrutura com a rede de chumbo incompleta: "Montar · chumbo".</summary>
        Lead,

        /// <summary>Estrutura com a rede completa: "Montar · vidro".</summary>
        Glass,

        /// <summary>Radial: "Montar · anel N de M".</summary>
        Ring,
    }
}
