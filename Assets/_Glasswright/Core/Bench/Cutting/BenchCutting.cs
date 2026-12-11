using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.State;

namespace Glasswright.Core.Bench.Cutting
{
    /// <summary>
    /// D02 · a mesa de corte na bancada (HTML: o gancho de Ftq.porQuadro em T06, gw10_ativo e concluir): só nos
    /// desenhos da v10 no corte de chumbo, uma vez por encomenda, antes de montar. As folhas escolhidas e o "cortado"
    /// ficam no registro da encomenda (HTML: E.folhas, E.cortado).
    /// </summary>
    public static class BenchCutting
    {
        /// <summary>A mesa de corte vale para o vitral e o corte (HTML: gw10_ativo, v10 e corte "chumbo").</summary>
        public static bool Applies(StainedGlass glass, CutKind cut) => glass.OnePiecePerRegion && cut == CutKind.Lead;

        /// <summary>
        /// Os moldes da mesa: as peças de vidro que não estão fixas nem sujas, na ordem da mesa, com a família, a área e
        /// a caixa bruta (HTML: pec, p.fam, p.area, p.bbBruto).
        /// </summary>
        public static List<CutPattern> Patterns(BenchTable table, IReadOnlyList<BenchPiece> cutPieces) =>
            table.Pieces.Where(p => !p.IsLead && !p.Fixed && !p.Dirty)
                .Select(p => new CutPattern(p.Shape.SourceIndex, cutPieces[p.Shape.SourceIndex].Traits.Family,
                    p.Shape.Area, p.Shape.RawBounds))
                .ToList();

        /// <summary>Os vidros que vieram do cliente: as peças sujas, que não passam pela mesa (HTML: daCasa).</summary>
        public static int FromClient(BenchTable table) => table.Pieces.Count(p => !p.IsLead && !p.Fixed && p.Dirty);

        /// <summary>
        /// Ao abrir a bancada: nada se já cortado; se alguma peça já foi montada, marca cortado sem abrir; com a opção
        /// da casa (<paramref name="houseCuts"/>), marca cortado e manda aos montes; senão abre a mesa.
        /// </summary>
        public static CuttingStart Start(BenchOrderRecord record, BenchTable table, bool houseCuts)
        {
            if (record.CutDone) return CuttingStart.None;
            if (table.Pieces.Any(p => p.Placed && !p.Fixed))
            {
                record.CutDone = true;
                return CuttingStart.None;
            }
            if (!houseCuts) return CuttingStart.Open;
            record.CutDone = true;
            return CuttingStart.Piles;
        }

        /// <summary>No fim da mesa: a folha de cada cor e o cortado vão para a encomenda (HTML: concluir).</summary>
        public static void Finish(BenchOrderRecord record, CuttingTable table)
        {
            foreach (var kv in table.Sheets) record.Sheets[kv.Key] = kv.Value;
            record.CutDone = true;
        }
    }
}
