using System;
using Glasswright.Core.Content;
using Glasswright.Core.Economy;
using Glasswright.Core.Flow;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C15 · a expedição enquanto a tela está aberta. Na v10.3 o caixote é sempre da casa (v10 C2: NV.auto("cx")), então
    /// ela embala tudo de uma vez; depois o caixote vai para a carroça e, na encomenda por carta, o Sr. Tobin o leva e a
    /// encomenda é entregue. A etapa não vai para o save: ela sai de onde os painéis estão. HTML: ln("expedicao")
    /// "Embalar tudo de uma vez" (step 0 → 6, NV.rep("cx")), hLoad (→ 7, de.panels = "carroca", de.shipped) e
    /// NV.depart (NV.deliver, de.panels = "enviado").
    /// </summary>
    public sealed class CrateSession
    {
        private readonly GameState _state;
        private readonly IGameContent _content;

        public CrateSession(GameState state, IGameContent content)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _content = content ?? throw new ArgumentNullException(nameof(content));
            Step = state.Panels switch
            {
                PanelsLocation.Crate => CrateStep.Packed,
                PanelsLocation.Cart => CrateStep.Loaded,
                _ => CrateStep.Packing,
            };
        }

        public CrateStep Step { get; private set; }

        /// <summary>A encomenda em curso chegou por carta (quem leva é o Sr. Tobin, de trem ou barco). HTML: de.kind === "carta".</summary>
        public bool IsLetter => !string.IsNullOrEmpty(_state.CurrentOrder) && !_content.IsCityOrder(_state.CurrentOrder);

        /// <summary>A casa embala os painéis, a palha, a tampa e o carimbo de uma vez. HTML: "Embalar tudo de uma vez".</summary>
        public bool PackAll()
        {
            if (Step != CrateStep.Packing || !ProductionFlow.Pack(_state)) return false;
            CraftFlow.Repeat(_state, CraftStage.Crate);
            Step = CrateStep.Packed;
            return true;
        }

        /// <summary>O caixote vai para a carroça. HTML: hLoad "Carregar na carroça"/"Despachar com o Sr. Tobin".</summary>
        public bool Load()
        {
            if (Step != CrateStep.Packed || !ProductionFlow.LoadCart(_state)) return false;
            Step = CrateStep.Loaded;
            return true;
        }

        /// <summary>
        /// O Sr. Tobin sai com o caixote da encomenda por carta e ela é entregue; devolve o pagamento (que chega no
        /// correio de amanhã), ou null fora da hora. HTML: NV.depart → NV.deliver(eid).
        /// </summary>
        public OrderPayment? Dispatch()
        {
            if (Step != CrateStep.Loaded || !IsLetter) return null;
            var payment = OrderFlow.Deliver(_state, _content, _state.CurrentOrder);
            Step = CrateStep.Dispatched;
            return payment;
        }

        /// <summary>Qual das falas do Sr. Tobin vai no dia (HTML: NV.FALAS.cam[(NV.dia() - 1) % NV.FALAS.cam.length]).</summary>
        public static int TobinRemark(int day, int count) => count <= 0 ? 0 : ((day - 1) % count + count) % count;
    }
}
