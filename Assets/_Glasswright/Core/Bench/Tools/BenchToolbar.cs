using System.Collections.Generic;
using System.Linq;

namespace Glasswright.Core.Bench.Tools
{
    /// <summary>
    /// D08 · as regras da barra de ferramentas da mesa: quais botões aparecem, em que ordem, quais ficam trancados
    /// com o preço da loja, e o Estojo (HTML: R1, z5, f.disponivel, ferrSt, gw103_barraExtra, gw103_estojo).
    /// </summary>
    public static class BenchToolbar
    {
        /// <summary>A ferramenta da Glass Co. do localizador (HTML: GW103_LOJA).</summary>
        public const string LocatorId = "L03";

        /// <summary>A ferramenta da Glass Co. da lupa (HTML: GW103_LOJA).</summary>
        public const string MagnifierId = "L04";

        /// <summary>As fichas do Estojo, na ordem do HTML (f2.ferramentas).</summary>
        public static readonly IReadOnlyList<string> KitIds =
            new[] { "F01", "F02", "F03", "F04", "F05", "F06", "F07", "F08", "F09", "F10", "F11", "F12" };

        // HTML: gw103_estojo, MAP das fichas da loja.
        private static readonly Dictionary<string, string> KitStore = new Dictionary<string, string>
        {
            { "F07", "L01" }, { "F08", "L02" }, { "F10", LocatorId }, { "F11", MagnifierId },
        };

        /// <summary>
        /// O nível de bancada que a ferramenta pede na casa (HTML: z5, {espalhar: 1, juntar: 1, chumbo: 2,
        /// bandejas: 2}; as outras, 0).
        /// </summary>
        public static int LevelFor(BenchTool tool) => tool switch
        {
            BenchTool.Spread => 1,
            BenchTool.Gather => 1,
            BenchTool.Lead => 2,
            BenchTool.Piles => 2,
            _ => 0,
        };

        /// <summary>A ferramenta da loja pode ser usada (HTML: f.disponivel).</summary>
        public static bool Available(ToolAccess access, string storeId, IReadOnlyCollection<string> owned) =>
            access == ToolAccess.Always || access == ToolAccess.Bought && owned.Contains(storeId);

        /// <summary>A ferramenta da Glass Co. para o jogador (HTML: ferrSt, sem as do kit).</summary>
        public static ToolStoreStatus Status(string storeId, BenchToolbarSetup setup) =>
            !setup.Owned.Contains(storeId) ? ToolStoreStatus.Missing
            : setup.Package.Contains(storeId) ? ToolStoreStatus.Arriving : ToolStoreStatus.Owned;

        /// <summary>
        /// Os botões da barra, de cima para baixo: borda, referência, espalhar, juntar, chumbo, montes, localizador,
        /// lupa e pano (HTML: R1), cada um com o nível da casa; depois, com xelins, o localizador e a lupa que ainda
        /// não podem ser usados, trancados (HTML: gw103_barraExtra). O "? Estojo" vem sempre por último e não entra
        /// na lista.
        /// </summary>
        public static List<ToolbarButton> Buttons(BenchToolbarSetup setup)
        {
            var locator = Available(setup.Locator, LocatorId, setup.Owned);
            var magnifier = Available(setup.Magnifier, MagnifierId, setup.Owned);
            var tools = new List<BenchTool> { BenchTool.Border };
            if (setup.ReferenceOn) tools.Add(BenchTool.Reference);
            tools.AddRange(new[] { BenchTool.Spread, BenchTool.Gather, BenchTool.Lead, BenchTool.Piles });
            if (locator) tools.Add(BenchTool.Locator);
            if (magnifier) tools.Add(BenchTool.Magnifier);
            if (setup.Cleaning) tools.Add(BenchTool.Cloth);

            var buttons = tools.Where(t => t == BenchTool.Cloth || setup.Level >= LevelFor(t))
                .Select(t => new ToolbarButton(t)).ToList();
            if (!setup.Coins) return buttons;
            if (!locator) buttons.Add(Locked(BenchTool.Locator, LocatorId, setup));
            if (!magnifier) buttons.Add(Locked(BenchTool.Magnifier, MagnifierId, setup));
            return buttons;
        }

        /// <summary>
        /// As linhas do Estojo: as fichas F01–F12, as da Ada e as da Glass Co. com o que falta (HTML: gw103_estojo).
        /// </summary>
        public static List<KitRow> Kit(BenchToolbarSetup setup) => KitIds.Select(id =>
        {
            if (!KitStore.TryGetValue(id, out var store)) return new KitRow(id, null, ToolStoreStatus.Owned, 0);
            return new KitRow(id, store, Status(store, setup), setup.Price(store));
        }).ToList();

        private static ToolbarButton Locked(BenchTool tool, string storeId, BenchToolbarSetup setup) =>
            new ToolbarButton(tool, true, Status(storeId, setup), setup.Price(storeId));
    }
}
