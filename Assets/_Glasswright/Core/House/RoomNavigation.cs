using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C01–C03 · em que cômodo da casa o jogador está e para onde Q/E e Esc levam. Entrar marca o cômodo como
    /// visitado (fica no save); Q/E só alternam entre os visitados; Esc volta pela porta (oficina → loja,
    /// pátio → oficina; na loja, Esc é a pausa). O cômodo atual não vai para o save: como no HTML, o jogo
    /// recomeça na loja. HTML: K0 (L25883), em (L25869), Jo (L25672), j0 (L25997).
    /// </summary>
    public sealed class RoomNavigation
    {
        // HTML: Jo = { oficina: "frente", patio: "oficina" }
        private static readonly Dictionary<string, string> Behind = new Dictionary<string, string>
        {
            { RoomIds.Workshop, RoomIds.Shop },
            { RoomIds.Yard, RoomIds.Workshop },
        };

        private readonly GameState _state;

        public RoomNavigation(GameState state)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
        }

        /// <summary>O cômodo atual (ie.room), ou null antes do primeiro <see cref="Enter"/>.</summary>
        public string Current { get; private set; }

        /// <summary>Para onde Esc leva; null na loja (lá Esc abre a pausa) ou antes de entrar.</summary>
        public string BackTarget => Current != null && Behind.TryGetValue(Current, out var r) ? r : null;

        /// <summary>Avisa a apresentação de que o cômodo mudou (troca por corte de câmera).</summary>
        public event Action<string> RoomChanged;

        /// <summary>Entra no cômodo e o marca como visitado. HTML: j0 (de.visited[n] = !0).</summary>
        public void Enter(string room)
        {
            if (!RoomIds.Order.Contains(room)) throw new ArgumentException($"Cômodo desconhecido: {room}", nameof(room));
            _state.VisitedRooms.Add(room);
            Current = room;
            RoomChanged?.Invoke(room);
        }

        /// <summary>
        /// O próximo cômodo visitado na direção de Q (-1) ou E (+1), dando a volta; null se nenhum outro foi visitado
        /// (o HTML mostra a legenda "Q/E alternam entre cômodos já visitados"). Não muda o cômodo. HTML: K0.
        /// </summary>
        public string Cycle(int direction)
        {
            if (Current == null) return null;
            var order = RoomIds.Order;
            var n = order.Count;
            var at = IndexOf(Current);
            for (var i = 1; i < n; i++)
            {
                var r = order[(at + direction * i + n * n) % n];
                if (_state.VisitedRooms.Contains(r)) return r;
            }
            return null;
        }

        private static int IndexOf(string room)
        {
            for (var i = 0; i < RoomIds.Order.Count; i++)
                if (RoomIds.Order[i] == room) return i;
            return -1;
        }
    }
}
