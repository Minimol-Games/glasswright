using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D11 · o relógio da mesa e as ajudas usadas (HTML: h1, F1, o1 e o passo Vs): conta o tempo de montagem fora da
    /// solda, antes de completar, sem tela por cima e com o jogador ativo (sem entrada por mais de 60 s o relógio
    /// para, HTML: f.ocioso com r8). As ajudas são guardadas na ordem em que foram usadas pela primeira vez.
    /// </summary>
    public sealed class TableTimer
    {
        /// <summary>Sem entrada por mais que isto, o jogador está ocioso (HTML: r8 = 60 000 ms).</summary>
        public const double IdleSeconds = 60;

        /// <summary>As ajudas que tiram o "sem ajuda" (HTML: o1 com "borda", "lupa", "localizador" e "sugestoes").</summary>
        public const string Border = "borda", Magnifier = "lupa", Locator = "localizador", Suggestions = "sugestoes";

        private readonly List<string> _aids = new List<string>();
        private double _sinceInput;

        /// <summary>
        /// O relógio, começando de <paramref name="seconds"/> e com <paramref name="aids"/> de uma mesa guardada (HTML:
        /// h1 = m?.tempo || 0, F1 = new Set(m?.ajudas || [])).
        /// </summary>
        public TableTimer(double seconds = 0, IEnumerable<string> aids = null)
        {
            Seconds = seconds;
            if (aids != null)
                foreach (var a in aids) Use(a);
        }

        /// <summary>Os segundos contados (HTML: h1).</summary>
        public double Seconds { get; private set; }

        /// <summary>As ajudas usadas, na ordem (HTML: F1).</summary>
        public IReadOnlyList<string> Aids => _aids;

        /// <summary>Montado sem ajuda (HTML: !F1.size).</summary>
        public bool NoHelp => _aids.Count == 0;

        /// <summary>O jogador está sem entrada há mais de 60 s (HTML: f.ocioso).</summary>
        public bool Idle => _sinceInput > IdleSeconds;

        /// <summary>Marca uma ajuda; true se é a primeira vez nesta mesa (HTML: o1).</summary>
        public bool Use(string aid)
        {
            if (string.IsNullOrEmpty(aid) || _aids.Contains(aid)) return false;
            _aids.Add(aid);
            return true;
        }

        /// <summary>Houve entrada do jogador (HTML: notarEntrada).</summary>
        public void NoteInput() => _sinceInput = 0;

        /// <summary>
        /// Um passo de <paramref name="dt"/> s (HTML: Vs): conta fora da solda (<paramref name="soldering"/>), antes de
        /// completar, sem tela por cima (<paramref name="covered"/>, HTML: L.sobre) e sem ócio. Devolve se contou.
        /// </summary>
        public bool Advance(double dt, bool soldering, bool complete, bool covered)
        {
            var idle = Idle;
            _sinceInput += dt;
            if (soldering || complete || covered || idle) return false;
            Seconds += dt;
            return true;
        }

        /// <summary>
        /// O tempo escrito como o HTML (t3): "1 h 05 min", "3 min 07 s" ou "42 s", arredondado como o Math.round do JS.
        /// </summary>
        public static string Format(double seconds)
        {
            var e = (int)math.max(0, math.floor(seconds + .5));
            int h = e / 3600, m = e % 3600 / 60, s = e % 60;
            if (h > 0) return h + " h " + m.ToString("00") + " min";
            if (m > 0) return m + " min " + s.ToString("00") + " s";
            return s + " s";
        }
    }
}
