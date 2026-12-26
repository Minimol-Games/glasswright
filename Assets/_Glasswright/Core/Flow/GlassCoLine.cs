namespace Glasswright.Core.Flow
{
    /// <summary>Uma linha do livro de pedidos da Glass Co.: vidro de uma família (m²) ou uma ferramenta (HTML: de.lista8).</summary>
    public readonly struct GlassCoLine
    {
        private GlassCoLine(string family, double squareMeters, string toolId, int sheet = -1)
        {
            Family = family;
            SquareMeters = squareMeters;
            ToolId = toolId;
            Sheet = sheet;
        }

        /// <summary>Família de vidro (az, rb, am, vd, cl); null numa linha de ferramenta.</summary>
        public string Family { get; }

        /// <summary>Quantidade de vidro em m².</summary>
        public double SquareMeters { get; }

        /// <summary>Ferramenta (L01–L05); null numa linha de vidro.</summary>
        public string ToolId { get; }

        /// <summary>A folha, pelo índice em <see cref="Glass.GlassSheets"/>, para o livro-caixa; −1 sem ela.</summary>
        public int Sheet { get; }

        public bool IsGlass => Family != null;

        public static GlassCoLine Glass(string family, double squareMeters, int sheet = -1) =>
            new GlassCoLine(family, squareMeters, null, sheet);

        public static GlassCoLine Tool(string toolId) => new GlassCoLine(null, 0, toolId);
    }
}
