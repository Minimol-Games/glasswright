namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D08 · o filtro "Ver só" da mesa (HTML: mesa.filtro): as peças soltas fora dele ficam esmaecidas e travadas.
    /// </summary>
    public enum TableFilter
    {
        /// <summary>Sem filtro (HTML: null).</summary>
        None,

        /// <summary>Só as peças da borda (HTML: "borda").</summary>
        Border,

        /// <summary>Só as dos cantos (HTML: "cantos"): da borda, com um vértice num canto do desenho.</summary>
        Corners,

        /// <summary>Só as com mais chumbo (HTML: "chumbo").</summary>
        Lead,
    }
}
