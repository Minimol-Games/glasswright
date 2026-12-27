using Glasswright.Core.Content;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.Flow
{
    /// <summary>B06/B07 · o vidro da casa: estoque inicial, débito no aceite, falta, carta guardada e a charrete.</summary>
    public static class GlassFlow
    {
        /// <summary>Famílias de vidro, na ordem do HTML (NV.FAMS).</summary>
        public static readonly string[] Families = { "az", "rb", "am", "vd", "cl" };

        /// <summary>Margem da Ada no estoque inicial, por família presente. HTML: NV.vidFresh (+0,3).</summary>
        public const double StartingMargin = 0.3;

        /// <summary>Encomendas cujo vidro já vem na estante no jogo novo. HTML: NV.vidFresh (E01, E02).</summary>
        private static readonly string[] StartingOrders = { "E01", "E02" };

        /// <summary>
        /// Garante o estado do vidro: no jogo novo, estoque = vidro de E01 + E02 + 0,3 por família presente;
        /// em save antigo sem vidro, desconta o que já foi aceito. HTML: NV.vidInit / NV.vidFresh.
        /// </summary>
        public static void Init(GameState s, IGameContent c)
        {
            if (s.Glass != null && s.Glass.Stock != null && s.Glass.Stock.Count > 0)
            {
                foreach (var f in Families) s.Glass.Stock.Set(f, s.Glass.Stock.Get(f));
                return;
            }

            var stock = new GlassAmounts();
            foreach (var f in Families) stock.Set(f, 0);
            foreach (var e in StartingOrders)
            {
                var need = c.GlassNeed(e);
                foreach (var f in need.Families) stock.Set(f, GlassRules.RoundTenth(stock.Get(f) + need.Get(f)));
            }
            foreach (var f in Families)
                if (stock.Get(f) != 0) stock.Set(f, GlassRules.RoundTenth(stock.Get(f) + StartingMargin));

            foreach (var e in c.OrderSequence)
            {
                var stage = s.Orders[e];
                if (stage == OrderStage.NotArrived || stage == OrderStage.Letter) continue;
                var need = c.GlassNeed(e);
                foreach (var f in need.Families) stock.Set(f, math.max(0, GlassRules.RoundTenth(stock.Get(f) - need.Get(f))));
            }
            s.Glass = new GlassState { Stock = stock };
        }

        /// <summary>O que falta (m²) por família para aceitar; vazio quando dá. HTML: NV.vidFalta.</summary>
        public static GlassAmounts Shortfall(GameState s, IGameContent c, string orderId)
        {
            var missing = new GlassAmounts();
            if (s.GlassMode != GlassMode.On) return missing;
            var need = c.GlassNeed(orderId);
            foreach (var f in need.Families)
            {
                var d = GlassRules.RoundTenth(need.Get(f) - (s.Glass != null ? s.Glass.Stock.Get(f) : 0));
                if (d > 0) missing.Set(f, d);
            }
            return missing;
        }

        /// <summary>Há vidro para a encomenda. HTML: NV.vidOk.</summary>
        public static bool HasGlassFor(GameState s, IGameContent c, string orderId) => Shortfall(s, c, orderId).Count == 0;

        /// <summary>Tira da estante o vidro da encomenda. HTML: NV.vidDebit.</summary>
        public static void Debit(GameState s, IGameContent c, string orderId)
        {
            if (s.GlassMode != GlassMode.On || s.Glass == null) return;
            var need = c.GlassNeed(orderId);
            foreach (var f in need.Families)
                s.Glass.Stock.Set(f, math.max(0, GlassRules.RoundTenth(s.Glass.Stock.Get(f) - need.Get(f))));
        }

        /// <summary>Guarda a carta no quadro (fica como "carta"). HTML: NV.vidGuard.</summary>
        public static void Guard(GameState s, string orderId)
        {
            if (!s.Glass.Guarded.Contains(orderId)) s.Glass.Guarded.Add(orderId);
            s.Orders[orderId] = OrderStage.Letter;
        }

        /// <summary>Só cartas ainda não aceitas ficam guardadas. HTML: NV.vidLimpaGuard.</summary>
        public static void CleanGuarded(GameState s) =>
            s.Glass.Guarded.RemoveAll(q => s.Orders[q] != OrderStage.Letter);

        /// <summary>A manhã traz o vidro pago: o pedido vai para a charrete. HTML: NV.vidChega.</summary>
        public static bool ArriveOrdered(GameState s)
        {
            var g = s.Glass;
            if (g == null || g.Ordered == null) return false;
            var cargo = new GlassAmounts();
            if (g.Cargo != null) foreach (var f in g.Cargo.Families) cargo.Set(f, g.Cargo.Get(f));
            foreach (var f in g.Ordered.Families) cargo.Set(f, GlassRules.RoundTenth(cargo.Get(f) + g.Ordered.Get(f)));
            g.Cargo = cargo;
            g.Ordered = null;
            g.TobinHasNews = true;
            return true;
        }

        /// <summary>
        /// Descarrega a charrete na estante e marca o vidro como recém-chegado. HTML: NV.vidUnloadDo; todo chamador põe
        /// de.vid.novo = !0 logo depois. Devolve o que saiu da charrete, ou null sem carga.
        /// </summary>
        public static GlassAmounts Unload(GameState s)
        {
            var g = s.Glass;
            if (g == null || g.Cargo == null) return null;
            var cargo = g.Cargo;
            foreach (var f in g.Cargo.Families) g.Stock.Set(f, GlassRules.RoundTenth(g.Stock.Get(f) + g.Cargo.Get(f)));
            g.Cargo = null;
            g.JustArrived = true;
            return cargo;
        }

        /// <summary>
        /// A encomenda aceita sem vidro gasta o dela assim que a estante o tem, e deixa de esperar quando já não está em
        /// produção. HTML: NV.vidSemVResolve e NV.vidAlvo.
        /// </summary>
        public static void SettleAcceptedWithoutGlass(GameState s, IGameContent c)
        {
            var id = s.Glass?.AcceptedWithoutGlass;
            if (string.IsNullOrEmpty(id)) return;
            if (s.CurrentOrder == id && OrderFlow.HasActiveOrder(s) && !s.Built)
            {
                if (!HasGlassFor(s, c, id)) return;
                Debit(s, c, id);
            }
            s.Glass.AcceptedWithoutGlass = null;
        }

        /// <summary>A encomenda da mesa ainda espera vidro. HTML: NV.vidMesaMsg.</summary>
        public static bool TableWaitsForGlass(GameState s, IGameContent c) =>
            !string.IsNullOrEmpty(s.Glass?.AcceptedWithoutGlass) && s.Glass.AcceptedWithoutGlass == s.CurrentOrder &&
            OrderFlow.HasActiveOrder(s) && !s.Built && !HasGlassFor(s, c, s.CurrentOrder);

        /// <summary>Há um vitral medido à espera da mesa, com o vidro dele. HTML: NV.descPodeMesa.</summary>
        public static bool CanStartTheOrder(GameState s, IGameContent c) =>
            OrderFlow.HasActiveOrder(s) && s.Measured && !s.Built && s.Panels == PanelsLocation.None && !TableWaitsForGlass(s, c);
    }
}
