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
            if (Step != MailDeskStep.Ready || CurrentObject != MailDeskObject.Letter) return false;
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
                || (Step == MailDeskStep.Ready && CurrentObject != MailDeskObject.Letter);
            if (!ready) return null;
            var item = MailFlow.ReadNext(_state, _content);
            Step = MailDeskStep.Waiting;
            Next();
            return item;
        }
    }
}
