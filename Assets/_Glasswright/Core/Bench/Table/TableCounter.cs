namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D11 · o contador da barra do topo (HTML: Y2, .t06-contador): "colocadas de total" e, quando o restauro parcial
    /// deixou peças fixas, "N já no lugar".
    /// </summary>
    public readonly struct TableCounter
    {
        public TableCounter(int placed, int total, int fixedPieces)
        {
            Placed = placed;
            Total = total;
            Fixed = fixedPieces;
        }

        /// <summary>As peças no lugar, contando as fixas (HTML: v.feitas + fixas).</summary>
        public int Placed { get; }

        /// <summary>Todas as peças da mesa (HTML: v.pecas.length).</summary>
        public int Total { get; }

        /// <summary>As peças que o restauro parcial deixou no lugar (HTML: pecas.filter(fixa)).</summary>
        public int Fixed { get; }
    }
}
