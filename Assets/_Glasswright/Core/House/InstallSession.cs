using System;
using Glasswright.Core.Content;
using Glasswright.Core.Economy;
using Glasswright.Core.Flow;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Core.Windows;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C10 · a instalação do vitral no cômodo do cliente: os painéis, a massa, o pano que cai e a janela acesa, quando a
    /// encomenda é entregue. Na memória a janela já está pronta e nada muda no jogo. As etapas não vão para o save: sair
    /// antes da revelação recomeça, como no HTML. HTML: ln("instal").
    /// </summary>
    public sealed class InstallSession
    {
        /// <summary>A massa fecha sozinha com 97% do contorno vedado (HTML: n.GWcov >= 0.97).</summary>
        public const double EnoughCoverage = 0.97;

        private readonly GameState _state;
        private readonly IGameContent _content;

        public InstallSession(GameState state, IGameContent content, string orderId, bool memory = false)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _content = content ?? throw new ArgumentNullException(nameof(content));
            OrderId = orderId;
            IsMemory = memory;
            PanelCount = WindowPanels.Count(content.StainedGlassShape(content.OrderStainedGlass(orderId)).Height);
            Knife = new PuttyKnife(Bead);
            if (!memory) return;
            PanelsPlaced = PanelCount;
            Bead.Fill(1);
            Step = InstallStep.Done;
        }

        public string OrderId { get; }

        /// <summary>Aberta pela parede de memórias: a janela já está no lugar (HTML: n.mem).</summary>
        public bool IsMemory { get; }

        public InstallStep Step { get; private set; }

        /// <summary>Quantos painéis o vitral tem, de 1 a 3 (HTML: NV.np()).</summary>
        public int PanelCount { get; }

        /// <summary>Quantos já estão no vão, de baixo para cima.</summary>
        public int PanelsPlaced { get; private set; }

        public PuttyBead Bead { get; } = new PuttyBead();

        public PuttyKnife Knife { get; }

        /// <summary>A casa encaixa os painéis e firma de uma vez, sem a massa (HTML: NV.auto("inst")).</summary>
        public bool HouseInstalls => CraftFlow.IsAuto(_state, CraftStage.Install);

        /// <summary>A casa passa a massa (HTML: NV.auto("massa")).</summary>
        public bool HousePutties => CraftFlow.IsAuto(_state, CraftStage.Putty);

        /// <summary>No jeito Aconchego dá para pular direto ao pano (HTML: GWinstalPular, tecla S).</summary>
        public bool CanSkip =>
            !IsMemory && Step <= InstallStep.Putty && _state.PlayStyle == PlayStyle.Cozy;

        /// <summary>O pagamento da entrega, depois da revelação (HTML: res = NV.deliver(eid)).</summary>
        public OrderPayment? Payment { get; private set; }

        /// <summary>A entrega deu um título novo: sai no jornal de amanhã (HTML: res.tituloNovo).</summary>
        public bool Promoted { get; private set; }

        /// <summary>Põe o próximo painel no vão; o último abre a massa (HTML: o tap de H.panels[t]).</summary>
        public bool PlacePanel()
        {
            if (Step != InstallStep.Panels) return false;
            if (++PanelsPlaced == PanelCount) Step = InstallStep.Putty;
            return true;
        }

        /// <summary>
        /// Os painéis e a massa prontos de uma vez: a casa instala, ou o jogador pulou. Vai direto ao pano.
        /// HTML: "Encaixar os painéis e firmar de uma vez" e a tecla S.
        /// </summary>
        public bool FinishAll()
        {
            if (Step > InstallStep.Putty || !(HouseInstalls || CanSkip)) return false;
            PanelsPlaced = PanelCount;
            Bead.Fill(1);
            Step = InstallStep.Cloth;
            return true;
        }

        /// <summary>A mão já vedou o bastante, ou a tecla deu a volta inteira (HTML: n.GWcov ≥ 0,97; prog.set e ≥ 1).</summary>
        public bool PuttyIsEnough =>
            Step == InstallStep.Putty && (Knife.Held >= 1 || Bead.Coverage >= EnoughCoverage);

        /// <summary>"A casa passa a massa": a volta inteira de uma vez, sem a faca correr (HTML: n.GWmAuto).</summary>
        public bool PuttyByTheHouse()
        {
            if (Step != InstallStep.Putty || !HousePutties) return false;
            Bead.Deposit(0, 1, 1, 0.25);
            return true;
        }

        /// <summary>
        /// Fecha a massa: ela assenta e o pano pode cair. Devolve o selo da mão, ou null fora da hora e quando a casa
        /// instala. HTML: n.GWmFim.
        /// </summary>
        public PuttyGrade? FinishPutty()
        {
            if (Step != InstallStep.Putty) return null;
            var quality = Bead.Quality;
            Bead.Settle();
            Step = InstallStep.Cloth;
            if (HouseInstalls) return null;
            if (quality >= 0.9 && Knife.Lifts <= 2) return PuttyGrade.SinglePass;
            return quality >= 0.78 ? PuttyGrade.WellSealed : PuttyGrade.Sealed;
        }

        /// <summary>
        /// O pano cai, a janela acende e a encomenda é entregue. Devolve true quando aconteceu.
        /// HTML: n.GWpanoCai → n.GWrevFim (NV.rep("inst"), NV.deliver, de.installed, de.panels = "inst").
        /// </summary>
        public bool Reveal()
        {
            if (Step != InstallStep.Cloth || OrderId != _state.CurrentOrder || !ProductionFlow.Install(_state, _content)) return false;
            AskForNote = CraftFlow.Repeat(_state, CraftStage.Install);
            Payment = OrderFlow.Deliver(_state, _content, OrderId);
            Promoted = _state.PendingTitleOrder == OrderId;
            Step = InstallStep.Revealed;
            return true;
        }

        /// <summary>É a hora do bilhete da Ada sobre "A casa faz" (HTML: NV.rep("inst") na 2ª vez).</summary>
        public bool AskForNote { get; private set; }

        /// <summary>O cartão de entrega fechou: falta voltar para casa (HTML: n.step = 99).</summary>
        public void CloseCard()
        {
            if (Step == InstallStep.Revealed) Step = InstallStep.Done;
        }
    }
}
