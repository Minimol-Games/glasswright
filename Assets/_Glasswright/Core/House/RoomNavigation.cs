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
    /// recomeça na loja. Uma tela 3D (correspondência, mapa…) abre por cima do cômodo atual e Esc volta a ele.
    /// HTML: K0 (L25883), em (L25869), Jo (L25672), j0 (L25997), Ls e tv (telas).
    /// </summary>
    public sealed class RoomNavigation
    {
        // HTML: Jo = { oficina: "frente", patio: "oficina" }
        private static readonly Dictionary<string, string> Behind = new Dictionary<string, string>
        {
            { RoomIds.Workshop, RoomIds.Shop },
            { RoomIds.Yard, RoomIds.Workshop },
        };

        // HTML: backTo das telas que voltam a outra tela.
        private static readonly Dictionary<string, string> ScreenBackTo = new Dictionary<string, string>
        {
            { ScreenIds.Visit, ScreenIds.Map },
            { ScreenIds.Measure, ScreenIds.Visit },
            { ScreenIds.Install, ScreenIds.Map },
        };

        private readonly GameState _state;
        private string _backTo;

        public RoomNavigation(GameState state)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
        }

        /// <summary>O cômodo atual (ie.room), ou null antes do primeiro <see cref="Enter"/>.</summary>
        public string Current { get; private set; }

        /// <summary>A tela 3D aberta (ie.scene === "S"), ou null quando o jogador está no cômodo.</summary>
        public string Screen { get; private set; }

        /// <summary>
        /// Para onde Esc leva: de uma tela, o cômodo de onde ela abriu (HTML: tv → Ls(n.backTo || n.room || "frente"));
        /// de um cômodo, o que fica atrás da porta; null na loja (lá Esc abre a pausa) ou antes de entrar.
        /// </summary>
        public string BackTarget =>
            Screen == ScreenIds.Memories ? RoomIds.Shop : // aberta pelo mapa, também volta à loja (HTML: n.room || "frente")
            Screen != null ? Current :
            Current != null && Behind.TryGetValue(Current, out var r) ? r : null;

        /// <summary>
        /// A tela para onde Esc leva quando a tela aberta volta a outra tela, e não ao cômodo (HTML: n.backTo, como a
        /// visita → mapa); null quando volta ao cômodo.
        /// </summary>
        public string BackScreen =>
            Screen == null ? null :
            _backTo ?? (ScreenBackTo.TryGetValue(Screen, out var back) ? back : null);

        /// <summary>Avisa a apresentação de que o cômodo mudou (troca por corte de câmera).</summary>
        public event Action<string> RoomChanged;

        /// <summary>Avisa a apresentação de que uma tela 3D abriu por cima do cômodo.</summary>
        public event Action<string> ScreenOpened;

        /// <summary>Entra no cômodo e o marca como visitado. HTML: j0 (de.visited[n] = !0).</summary>
        public void Enter(string room)
        {
            if (!RoomIds.Order.Contains(room)) throw new ArgumentException($"Cômodo desconhecido: {room}", nameof(room));
            _state.VisitedRooms.Add(room);
            Current = room;
            Screen = null;
            _backTo = null;
            RoomChanged?.Invoke(room);
        }

        /// <summary>
        /// O próximo cômodo visitado na direção de Q (-1) ou E (+1), dando a volta; null se nenhum outro foi visitado
        /// (o HTML mostra a legenda "Q/E alternam entre cômodos já visitados"). Não muda o cômodo. HTML: K0.
        /// </summary>
        public string Cycle(int direction)
        {
            if (Current == null || Screen != null) return null;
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

        /// <summary>
        /// Abre uma tela 3D por cima do cômodo atual (estação "screen"); o cômodo continua o atual, para Esc voltar a
        /// ele. HTML: Pf → Ls(n.to, { push: n }).
        /// </summary>
        /// <param name="screen">A tela.</param>
        /// <param name="backTo">
        /// A tela para onde Esc volta desta vez, se não for a de sempre: a instalação aberta como memória volta à parede
        /// (HTML: n.backTo = n.mem ? "memorias" : "mapa").
        /// </param>
        public void OpenScreen(string screen, string backTo = null)
        {
            if (Current == null) throw new InvalidOperationException("Abrir uma tela pede um cômodo atual.");
            Screen = screen ?? throw new ArgumentNullException(nameof(screen));
            _backTo = backTo;
            ScreenOpened?.Invoke(screen);
        }

        private static int IndexOf(string room)
        {
            for (var i = 0; i < RoomIds.Order.Count; i++)
                if (RoomIds.Order[i] == room) return i;
            return -1;
        }
    }
}
