using System;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C11 · a mesa do correio enquanto a tela está aberta: o primeiro item da fila vai ao centro, a carta abre com um
    /// gesto e "Ler e guardar" aplica o efeito (<see cref="MailFlow.ReadNext"/>) e traz o próximo; sem itens, o correio
    /// do dia está lido. A etapa não vai para o save: a tela recomeça do zero ao abrir. HTML: correio n.sub, n.next,
    /// a espátula (prog.done → n.sub = 2), o tap de "Ler e guardar", n.done1 e n.finish.
    /// </summary>
    public sealed class MailDeskSession
    {
        private readonly GameState _state;
        private readonly IGameContent _content;

        public MailDeskSession(GameState state, IGameContent content)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public MailDeskStep Step { get; private set; } = MailDeskStep.Waiting;

        /// <summary>O item no centro da mesa (o primeiro da fila), ou null.</summary>
        public MailItem Current => OnTheCentre && _state.Mail.Count > 0 ? _state.Mail[0] : null;

        /// <summary>O objeto do item no centro, ou null.</summary>
        public MailDeskObject? CurrentObject => Current is { } item ? MailDesk.ObjectFor(item.Kind) : (MailDeskObject?)null;

        /// <summary>A dica no alto da mesa (HTML: correio hint(n), com de.mail[0]).</summary>
        public MailDeskHint Hint => MailDesk.HintFor(_state, _content, Step, Step == MailDeskStep.Done ? null : Current);

        /// <summary>O botão da carta do centro, ou null. HTML: correio rt verb.</summary>
        public MailKeepAction? CurrentKeep => Current is { } item ? MailDesk.KeepAction(_state, item) : (MailKeepAction?)null;

        /// <summary>A legenda do último item guardado. HTML: o msg de n.done1.</summary>
        public MailKeptMessage LastMessage { get; private set; }

        /// <summary>
        /// Em quantos segundos o bilhete da Ada sobre o vidro aparece depois do último item guardado; 0 sem bilhete.
        /// HTML: NV.vidAda("ada.vidroE03").
        /// </summary>
        public double AdaGlassNoteDelay { get; private set; }

        /// <summary>A encomenda do último item guardado (para o nome ou a cidade da legenda), ou null.</summary>
        public string LastOrderId { get; private set; }

        /// <summary>Folhas à vista na pilha do canto, sem a do centro. HTML: n.refreshPile.</summary>
        public int PileSheets => MailDesk.PileSheets(_state.Mail.Count, OnTheCentre);

        private bool OnTheCentre => Step == MailDeskStep.Ready || Step == MailDeskStep.Open;

        /// <summary>
        /// Traz o primeiro item da fila ao centro; com a fila vazia, o correio do dia está lido. HTML: n.next (sem item,
        /// n.finish).
        /// </summary>
        public void Next()
        {
            if (_state.Mail.Count == 0)
            {
                MailFlow.Finish(_state);
                Step = MailDeskStep.Done;
                return;
            }
            Step = MailDeskStep.Ready;
        }

        /// <summary>Abre a carta do centro (o gesto da espátula). HTML: rt "Abrir a carta", prog.done → n.sub = 2.</summary>
        public bool Open()
        {
            if (Step != MailDeskStep.Ready || !Opens(CurrentObject)) return false;
            Step = MailDeskStep.Open;
            return true;
        }

        /// <summary>
        /// Lê e guarda o item do centro e traz o próximo; devolve o item lido, ou null se ainda não pode. A carta precisa
        /// estar aberta; o maço e o postal ainda não têm gesto e são lidos direto do centro (fatia do C11).
        /// HTML: tap de "Ler e guardar" → efeito por tipo → n.done1 → n.next.
        /// </summary>
        public MailItem Keep()
        {
            var ready = Step == MailDeskStep.Open
                || (Step == MailDeskStep.Ready && !Opens(CurrentObject));
            if (!ready) return null;
            var head = _state.Mail[0];
            var message = MailDesk.KeptMessage(_state, _content, head);
            var item = MailFlow.ReadNext(_state, _content);
            LastMessage = message;
            LastOrderId = item.OrderId;
            AdaGlassNoteDelay = MailDesk.TakeAdaGlassNote(_state, _content, item.OrderId, message);
            Step = MailDeskStep.Waiting;
            Next();
            return item;
        }

        // A carta abre com a espátula, o postal se vira e o maço solta o barbante (pagamento, pacote ou disco).
        private static bool Opens(MailDeskObject? o) => o != null;
    }
}
