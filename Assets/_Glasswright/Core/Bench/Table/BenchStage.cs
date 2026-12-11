namespace Glasswright.Core.Bench.Table
{
    /// <summary>D03 · a etapa da mesa da bancada (HTML: S). D06 · a solda. D07 · o polimento.</summary>
    public enum BenchStage
    {
        /// <summary>Limpar as peças sujas na bandeja antes de montar (HTML: "preparar").</summary>
        Prepare,

        /// <summary>Montar o vitral (HTML: "montar").</summary>
        Assemble,

        /// <summary>Soldar as juntas, com a mesa completa (HTML: "soldar", D06).</summary>
        Solder,

        /// <summary>
        /// Tirar o pó de giz com o pano, depois da solda (HTML: Ftq.polindo; o S continua "soldar", e a barra de fases
        /// acende "polir", D07).
        /// </summary>
        Polish,
    }
}
