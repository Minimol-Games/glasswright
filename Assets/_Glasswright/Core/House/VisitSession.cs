using Glasswright.Core.Flow;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C08 · a conversa da visita ao cliente da cidade: três falas, uma por clique (nada avança por tempo), e a janela
    /// só libera a medição depois da última. Com "A casa faz" na conversa, uma linha de resumo que ainda pede um
    /// clique. HTML: ln("visita") enter (NV.rep("vis"), quick = NV.auto("vis")), GWsay e GWfim; VIS[eid].ante.
    /// </summary>
    public sealed class VisitSession
    {
        /// <summary>Falas da conversa de cada cliente (HTML: VIS[eid].ante.length).</summary>
        public const int ConversationLines = 3;

        private readonly GameState _state;

        public VisitSession(GameState state, string orderId)
        {
            _state = state;
            OrderId = orderId;
            Room = RoomOf(orderId);
        }

        public string OrderId { get; }

        /// <summary>O cômodo montado para a visita (HTML: NV.cidade[eid] → buildClient).</summary>
        public string Room { get; }

        /// <summary>A casa conduz a conversa: só a linha de resumo (HTML: NV.auto("vis")).</summary>
        public bool Quick { get; private set; }

        /// <summary>A fala mostrada, de 0 (HTML: n.step − 1); no resumo, a última, pela expressão.</summary>
        public int Line { get; private set; }

        /// <summary>A fala mostrada é a última (HTML: { ultima }).</summary>
        public bool IsLastLine => Line == ConversationLines - 1;

        /// <summary>A conversa acabou (HTML: n.GWfim).</summary>
        public bool Finished { get; private set; }

        /// <summary>"Medir a janela" e o objeto de história só depois da conversa (HTML: on: () => !!n.GWfim).</summary>
        public bool CanMeasure => Finished;

        /// <summary>
        /// Abre a visita: conta a etapa e põe a primeira fala (ou o resumo). Devolve true quando é a hora do bilhete da
        /// Ada sobre "A casa faz" (HTML: NV.rep("vis") no enter).
        /// </summary>
        public bool Start()
        {
            Quick = CraftFlow.IsAuto(_state, CraftStage.Visit);
            Line = Quick ? ConversationLines - 1 : 0;
            Finished = false;
            return CraftFlow.Repeat(_state, CraftStage.Visit);
        }

        /// <summary>O clique que fecha a fala mostrada: vem a próxima, ou a conversa acaba (HTML: o fim do Oe.say).</summary>
        public void Advance()
        {
            if (Finished) return;
            if (Quick || IsLastLine) Finished = true;
            else Line++;
        }

        /// <summary>O cômodo do cliente de uma encomenda (HTML: NV.cidade).</summary>
        public static string RoomOf(string orderId) => orderId switch
        {
            "E02" => "sala",
            "E05" => "capela",
            _ => "cozinha",
        };
    }
}
