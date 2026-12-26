using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// E03 · o registro da estante aberto: o que há, o que vem e o que falta de cada família para a encomenda que espera
    /// vidro. Só informa; a compra é na Glass Co. HTML: SCR.est.
    /// </summary>
    public sealed class RackLedger
    {
        /// <summary>Riscos desenhados por família; o resto vira "+N" (HTML: tally MAX).</summary>
        public const int MaxMarks = 40;

        private const string DefaultFamily = "rb";

        /// <summary>
        /// Abre e anota o estoque de agora, para a próxima vez dizer o que chegou e o que foi usado. A linha escolhida é a
        /// primeira família que falta; senão, a primeira que chegou; senão, os rubis (HTML: open).
        /// </summary>
        public RackLedger(GameState state, IGameContent content)
        {
            GlassFlow.Init(state, content);
            var glass = state.Glass;
            // HTML: guardEid só com o vidro contado (md === "on").
            OrderId = state.GlassMode == GlassMode.On ? GuidanceRules.GlassTarget(state) : null;
            var need = OrderId != null ? content.GlassNeed(OrderId) : new GlassAmounts();
            Rows = GlassSheets.RackFamilies.Select(f => Row(glass, need, f)).ToArray();
            MissingTotal = Rows.Aggregate(0.0, (sum, r) => GlassRules.RoundTenth(sum + r.Missing));
            // HTML: Math.round família a família; é a estimativa, sem o arredondamento a 0,2 m² da compra.
            MissingCost = Rows.Sum(r => (int)math.floor(r.Missing * content.FamilyPrices[r.Family] + 0.5));
            Verdict = Judge(state.GlassMode);
            ShortOfCoins = MissingTotal > 0 && MissingCost > state.Coins && glass.Ordered == null && glass.Cargo == null;

            var shortfall = OrderId != null ? GlassFlow.Shortfall(state, content, OrderId) : new GlassAmounts();
            Selected = (Rows.FirstOrDefault(r => shortfall.Get(r.Family) > 0) ?? Rows.FirstOrDefault(r => r.NewSheets > 0))?.Family
                ?? DefaultFamily;

            var seen = new GlassAmounts();
            foreach (var r in Rows) seen.Set(r.Family, r.Stock);
            glass.LedgerStock = seen;
        }

        /// <summary>A encomenda que espera vidro, ou null.</summary>
        public string OrderId { get; }

        /// <summary>As famílias, na ordem da estante.</summary>
        public IReadOnlyList<RackLedgerRow> Rows { get; }

        /// <summary>A família escolhida.</summary>
        public string Selected { get; private set; }

        /// <summary>Quanto falta ao todo, em m².</summary>
        public double MissingTotal { get; }

        /// <summary>Uns quantos xelins custa o que falta.</summary>
        public int MissingCost { get; }

        public RackVerdict Verdict { get; }

        /// <summary>A lata não paga o que falta e nada foi pedido: entra o bilhete da galeria.</summary>
        public bool ShortOfCoins { get; }

        /// <summary>Chegou vidro desde a última vez.</summary>
        public bool JustArrived => Rows.Any(r => r.NewSheets > 0);

        public void Select(string family)
        {
            if (GlassSheets.RackFamilies.Contains(family)) Selected = family;
        }

        /// <summary>Anda na lista, parando nas pontas (HTML: key).</summary>
        public void Move(int step)
        {
            var families = GlassSheets.RackFamilies;
            var i = 0;
            while (families[i] != Selected) i++;
            Selected = families[math.clamp(i + step, 0, families.Count - 1)];
        }

        /// <summary>Quantas folhas de 0,1 m² (HTML: Math.round(m2 * 10)).</summary>
        internal static int Tenths(double squareMeters) => (int)math.floor(squareMeters * 10 + 0.5);

        private static RackLedgerRow Row(GlassState glass, GlassAmounts need, string family)
        {
            var ordered = glass.Ordered?.Get(family) ?? 0;
            var cargo = glass.Cargo?.Get(family) ?? 0;
            var row = new RackLedgerRow(family)
            {
                Stock = glass.Stock.Get(family),
                Coming = GlassRules.RoundTenth(ordered + cargo),
                Ordered = ordered > 0,
                InTheYard = cargo > 0 && !(ordered > 0),
                Need = need.Get(family),
            };
            row.Missing = Math.Max(0, GlassRules.RoundTenth(row.Need - row.Stock - row.Coming));
            row.State = !(row.Need > 0) ? RackNeed.None
                : row.Missing > 0 ? RackNeed.Missing
                : row.Stock >= row.Need ? RackNeed.OnTheRack
                : RackNeed.WithTheCart;
            if (glass.LedgerStock == null) return row;
            var change = GlassRules.RoundTenth(row.Stock - glass.LedgerStock.Get(family));
            if (change > 0) row.NewSheets = Tenths(change);
            else if (change < 0) row.Used = -change;
            return row;
        }

        private RackVerdict Judge(GlassMode mode)
        {
            if (mode == GlassMode.Relax) return RackVerdict.GlassComesWithTheLetter;
            if (OrderId == null) return RackVerdict.NoLetter;
            if (MissingTotal > 0) return RackVerdict.Missing;
            return Rows.Any(r => r.State == RackNeed.WithTheCart) ? RackVerdict.OnTheWay : RackVerdict.Enough;
        }
    }
}
