using System.Collections.Generic;

namespace Glasswright.Core.Bench.Tools
{
    /// <summary>E08 · os cartões de ferramenta nova (HTML: GWL8 CARTOES e CART_ORD).</summary>
    public static class ToolCards
    {
        private static readonly Dictionary<string, ToolCard> Cards = new Dictionary<string, ToolCard>
        {
            ["referencia"] = new ToolCard("referencia", "Q", "ref"),
            ["borda"] = new ToolCard("borda", "B", "borda"),
            ["pano"] = new ToolCard("pano", null, "panoc"),
            ["panoMacio"] = new ToolCard("panoMacio", null, "pano", store: true),
            ["espalhar"] = new ToolCard("espalhar", "E", "espalhar", key2: "J"),
            ["chumbo"] = new ToolCard("chumbo", "K", "chumbo"),
            ["bandejas"] = new ToolCard("bandejas", "T", "montes"),
            ["sugerir"] = new ToolCard("sugerir", "T", "cor", store: true),
            ["sugerirForma"] = new ToolCard("sugerirForma", "T", "forma", store: true, group: "sugerir"),
            ["montesCor"] = new ToolCard("montesCor", "T", "cor", store: true),
            ["lupa"] = new ToolCard("lupa", "L", "lupa", store: true),
            ["localizador"] = new ToolCard("localizador", "F", "local", store: true),
            ["ferro"] = new ToolCard("ferro", null, "ferro"),
        };

        /// <summary>A ordem dos cartões na prateleira (HTML: CART_ORD).</summary>
        public static IReadOnlyList<string> Order { get; } = new[]
        {
            "referencia", "borda", "pano", "ferro", "espalhar", "chumbo", "bandejas", "sugerir", "panoMacio", "lupa",
            "localizador",
        };

        /// <summary>O cartão pelo id, ou null (HTML: CARTOES[id]).</summary>
        public static ToolCard Get(string id) => id != null && Cards.TryGetValue(id, out var c) ? c : null;
    }
}
