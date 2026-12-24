using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C10 · o comentário do cliente sobre o vidro, no fim da entrega: vale a folha que mais apareceu na mesa de corte.
    /// HTML: GW10folhaFala(fim, eid).
    /// </summary>
    public static class SheetRemark
    {
        /// <summary>
        /// A folha comentada (0 catedral, 1 opalescente, 2 martelado), ou null sem mesa de corte. No empate ganha a
        /// catedral e, depois, a opalescente.
        /// </summary>
        public static int? For(IReadOnlyDictionary<ColorFamily, int> sheets)
        {
            if (sheets == null || sheets.Count == 0) return null;
            var n = new int[3];
            foreach (var s in sheets) n[s.Value]++;
            return n[1] >= n[2] && n[1] > n[0] ? 1 : n[2] > n[0] ? 2 : 0;
        }
    }
}
