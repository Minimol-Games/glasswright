using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// B03/C09–C15 · as etapas da encomenda em produção, no estado (os gestos e animações ficam com a apresentação):
    /// medir, montar na bancada, levar ao pátio, embalar, carregar a charrete e instalar. A entrega é OrderFlow.Deliver.
    /// Cada etapa só vale na sua vez e devolve false fora dela.
    /// </summary>
    public static class ProductionFlow
    {
        /// <summary>A medição terminou. HTML: tela "medicao" (L8533).</summary>
        public static bool Measure(GameState s)
        {
            if (!OrderFlow.HasActiveOrder(s) || s.Measured) return false;
            s.Measured = true;
            s.MeasuredDay = s.Day;
            s.Orders[s.CurrentOrder] = OrderStage.Measured;
            return true;
        }

        /// <summary>
        /// A bancada terminou o vitral da encomenda: os painéis ficam montados na mesa e o nível de ferramentas sobe.
        /// HTML: GWhook.benchDone → GW.closeBench(true) (L2225) e de.ferrNiv++ (L23928).
        /// </summary>
        public static bool CompleteOnBench(GameState s)
        {
            if (!OrderFlow.HasActiveOrder(s) || s.Built) return false;
            s.Built = true;
            s.Panels = PanelsLocation.Table;
            // HTML: cs, f.enc(o).mesa = null.
            if (s.BenchOrders.TryGetValue(s.CurrentOrder, out var record)) record.Table = null;
            s.Orders[s.CurrentOrder] = OrderStage.Built;
            s.ToolLevel++;
            return true;
        }

        /// <summary>"Levar ao caixote": os painéis vão para o cavalete do pátio, acesos. HTML: mesa (L11622).</summary>
        public static bool CarryToYard(GameState s)
        {
            if (s.Panels != PanelsLocation.Table || !s.Built) return false;
            s.Panels = PanelsLocation.Yard;
            s.Lit = true;
            return true;
        }

        /// <summary>Painéis guardados no caixote (palha, tampa e pregos). HTML: expedição (L12732).</summary>
        public static bool Pack(GameState s)
        {
            if (s.Panels != PanelsLocation.Yard) return false;
            s.Panels = PanelsLocation.Crate;
            return true;
        }

        /// <summary>O caixote vai para a charrete. HTML: expedição (L13152).</summary>
        public static bool LoadCart(GameState s)
        {
            if (s.Panels != PanelsLocation.Crate) return false;
            s.Panels = PanelsLocation.Cart;
            s.Shipped = true;
            return true;
        }

        /// <summary>Instala os painéis na janela do cliente (só encomenda presencial). HTML: tela "instal" (L9103).</summary>
        public static bool Install(GameState s, IGameContent c)
        {
            if (s.Panels != PanelsLocation.Cart || string.IsNullOrEmpty(s.CurrentOrder) || !c.IsCityOrder(s.CurrentOrder)) return false;
            s.Installed = true;
            s.Panels = PanelsLocation.Installed;
            return true;
        }

        /// <summary>Puxa o lençol de uma estação. HTML: NV.pullSheet / clearSheet.</summary>
        public static void PullSheet(GameState s, string stationId) => s.Sheets[stationId] = 0;
    }
}
