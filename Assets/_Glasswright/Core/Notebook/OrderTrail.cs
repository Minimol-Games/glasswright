using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.State;

namespace Glasswright.Core.Notebook
{
    /// <summary>
    /// A trilha de oito passos de uma encomenda: Carta, Medida, Vidro, Montagem, Solda, Caixote, Charrete, Entrega.
    /// HTML: SCR.cad trilha.
    /// </summary>
    public sealed class OrderTrail
    {
        public const int StepCount = 8;
        private const int GlassStep = 2;

        private readonly bool[] _done;

        private OrderTrail(bool[] done, int current)
        {
            _done = done;
            Current = current;
        }

        public IReadOnlyList<bool> Done => _done;

        /// <summary>O passo de agora (0 a 7), ou 8 com a encomenda entregue.</summary>
        public int Current { get; }

        public static OrderTrail Of(GameState s, IGameContent c, string orderId)
        {
            var stage = s.Orders[orderId];
            var delivered = stage == OrderStage.Delivered;
            var working = orderId == s.CurrentOrder && GuidanceRules.HasActiveOrder(s);
            var guarded = s.Glass != null && s.Glass.Guarded.Contains(orderId);
            var read = stage != OrderStage.Letter || guarded;
            // A encomenda por correio traz a planta: a medida vem com a carta.
            var measured = delivered || working && s.Measured || read && stage == OrderStage.Letter && !c.IsCityOrder(orderId);
            var glass = delivered || working || guarded && GlassFlow.HasGlassFor(s, c, orderId);
            var built = delivered || working && s.Built;
            var crated = delivered || working && built && (s.Panels == PanelsLocation.Cart || s.Shipped);
            var carried = delivered || working && (s.Shipped || s.Installed);
            // HTML: a Montagem também fica pronta com encomendas[q].soldada; o porte só guarda o vitral pronto.
            var done = new[] { read, measured, glass, built, built, crated, carried, delivered };
            var at = System.Array.IndexOf(done, false);
            // A carta que espera no quadro pede o vidro antes da visita.
            if (guarded && !glass) at = GlassStep;
            return new OrderTrail(done, at < 0 ? StepCount : at);
        }
    }
}
