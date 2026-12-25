namespace Glasswright.Core.State
{
    /// <summary>Uma linha do livro de pedidos da Glass Co., ainda não paga: uma folha de vidro ou uma ferramenta (HTML: item de de.lista8).</summary>
    public sealed class OrderBookLine
    {
        /// <summary>A folha, pelo índice em <see cref="Glass.GlassSheets"/> (i); só vale numa linha de vidro.</summary>
        public int Sheet { get; set; }

        /// <summary>m² da folha, de 0,1 a 1 (q).</summary>
        public double SquareMeters { get; set; }

        /// <summary>A ferramenta (id); null numa linha de vidro.</summary>
        public string ToolId { get; set; }

        public bool IsGlass => ToolId == null;
    }
}
