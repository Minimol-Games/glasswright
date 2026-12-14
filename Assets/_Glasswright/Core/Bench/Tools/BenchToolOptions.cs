namespace Glasswright.Core.Bench.Tools
{
    /// <summary>
    /// D09 · as opções do jogo que decidem as ferramentas da loja na mesa e o "Arrumar a mesa" (HTML: mesa.localizador,
    /// mesa.lupa, mesa.bandejas e f.s.presetBase === "aconchego").
    /// </summary>
    public sealed class BenchToolOptions
    {
        public BenchToolOptions(ToolAccess locator, ToolAccess magnifier, ToolAccess pileHelp, bool cozy)
        {
            Locator = locator;
            Magnifier = magnifier;
            PileHelp = pileHelp;
            Cozy = cozy;
        }

        /// <summary>Localizador (L03; HTML: mesa.localizador).</summary>
        public ToolAccess Locator { get; }

        /// <summary>Lupa (L04; HTML: mesa.lupa).</summary>
        public ToolAccess Magnifier { get; }

        /// <summary>Montes pela cor (L01) e pela forma (L02) (HTML: mesa.bandejas).</summary>
        public ToolAccess PileHelp { get; }

        /// <summary>O jogo é do jeito Aconchego: a mesa mostra "Arrumar a mesa" (HTML: presetBase "aconchego").</summary>
        public bool Cozy { get; }

        /// <summary>
        /// O valor de uma opção de ferramenta da loja (HTML: disponivel: "ligad…" sempre, "comprad…" só comprada,
        /// o resto nunca).
        /// </summary>
        public static ToolAccess Access(string value) =>
            value != null && value.StartsWith("ligad") ? ToolAccess.Always
            : value != null && value.StartsWith("comprad") ? ToolAccess.Bought
            : ToolAccess.Never;
    }
}
