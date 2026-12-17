using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.State;

namespace Glasswright.Core.Bench.Tools
{
    /// <summary>
    /// E08 · a fila dos cartões de ferramenta nova (HTML: GWL8 cartao, cartProx, SCR.cartao): um cartão por vez, uma vez
    /// por ferramenta (<see cref="GameState.ToolCardsSeen"/>, o de.ferrCard); espera a mão soltar o botão da mesa; só
    /// aceita o "Entendi" depois de ,6 s; ao fechar, marca o cartão como visto e chama quem pediu.
    /// </summary>
    public sealed class ToolCardQueue
    {
        /// <summary>O "Entendi" vale depois deste tempo aberto, s (HTML: performance.now() - S.t0 &gt; 600).</summary>
        public const double ConfirmAfter = .6;

        /// <summary>O botão perde o ar apagado depois deste tempo, s (HTML: a classe espera, 700 ms).</summary>
        public const double ButtonAfter = .7;

        /// <summary>Com o botão apertado na mesa há menos que isto, s, o cartão espera (HTML: __gwBtn, 4000 ms).</summary>
        public const double HeldWait = 4;

        private readonly GameState _state;
        private readonly List<Pending> _queue = new List<Pending>();
        private Pending _open;

        public ToolCardQueue(GameState state) => _state = state;

        /// <summary>O cartão aberto, ou null.</summary>
        public ToolCard Current => _open?.Card;

        /// <summary>Quando o cartão aberto abriu, no relógio de quem chama.</summary>
        public double OpenedAt { get; private set; }

        /// <summary>O cartão já foi visto (HTML: cartVisto).</summary>
        public bool Seen(string id)
        {
            var card = ToolCards.Get(id);
            return card != null && _state.ToolCardsSeen.Contains(card.Group);
        }

        /// <summary>
        /// Pede o cartão; sem cartão, já visto, já na fila ou aberto, chama <paramref name="done"/> na hora e devolve
        /// false. <paramref name="valid"/> é conferido na hora de abrir (HTML: cartao(id, cb, vale)).
        /// </summary>
        public bool Request(string id, Action done, Func<bool> valid = null)
        {
            var card = ToolCards.Get(id);
            if (card == null || Seen(id) || _queue.Any(r => r.Card.Id == id) || Current?.Id == id)
            {
                done?.Invoke();
                return false;
            }
            _queue.Add(new Pending(card, done, valid));
            return true;
        }

        /// <summary>
        /// Abre o próximo da fila, se nenhum está aberto e a mão não segura um botão da mesa há menos de 4 s
        /// (<paramref name="heldFor"/> negativo: nada seguro). O que não vale mais é pulado com a volta (HTML: cartProx).
        /// </summary>
        public void Update(double now, double heldFor = -1)
        {
            if (_open != null || _queue.Count == 0) return;
            if (heldFor >= 0 && heldFor < HeldWait) return;
            while (_queue.Count > 0)
            {
                var next = _queue[0];
                _queue.RemoveAt(0);
                if (next.Valid != null && !next.Valid())
                {
                    next.Done?.Invoke();
                    continue;
                }
                _open = next;
                OpenedAt = now;
                return;
            }
        }

        /// <summary>O "Entendi" já tem cor cheia (HTML: a classe espera sai).</summary>
        public bool ButtonReady(double now) => _open != null && now - OpenedAt >= ButtonAfter - 1e-9;

        /// <summary>
        /// O "Entendi" (botão, Enter, Espaço ou Esc): depois de ,6 s fecha, marca visto e chama quem pediu
        /// (HTML: SCR.cartao.act, key e fim).
        /// </summary>
        public bool Confirm(double now)
        {
            if (_open == null || now - OpenedAt <= ConfirmAfter) return false;
            var r = _open;
            _open = null;
            _state.ToolCardsSeen.Add(r.Card.Group);
            r.Done?.Invoke();
            return true;
        }

        /// <summary>A mesa fechou com o cartão aberto: tudo sai sem contar como visto (HTML: aborta).</summary>
        public void Abort()
        {
            _open = null;
            _queue.Clear();
        }

        private sealed class Pending
        {
            public Pending(ToolCard card, Action done, Func<bool> valid)
            {
                Card = card;
                Done = done;
                Valid = valid;
            }

            public ToolCard Card { get; }
            public Action Done { get; }
            public Func<bool> Valid { get; }
        }
    }
}
