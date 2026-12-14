namespace Glasswright.Core.Bench.Table
{
    /// <summary>D06 · o selo no fim da solda, pelas gotas limpas das chaves (HTML: gwSelo no _terminar).</summary>
    public enum SolderSeal
    {
        /// <summary>Sem selo: solda automática ou sem juntas.</summary>
        None,

        /// <summary>Menos de 70% das gotas limpas (HTML: "solda firme · N pontos").</summary>
        Firm,

        /// <summary>70% ou mais das gotas limpas (HTML: "solda limpa · n de N gotas limpas").</summary>
        Clean,

        /// <summary>Todas as gotas limpas (HTML: "solda de mestre · N de N gotas limpas").</summary>
        Master,
    }
}
