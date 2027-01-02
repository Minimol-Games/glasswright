namespace Glasswright.Core.State
{
    /// <summary>
    /// A11 · o tempo de jogo do save, sem o tempo parado: um minuto sem tocar em nada descarta a pausa inteira
    /// (HTML: notarEntrada, passarTempo, _descarregar, r8 = 6e4).
    /// </summary>
    public sealed class PlayClock
    {
        /// <summary>Quanto tempo sem entrada ainda conta como jogo, em segundos.</summary>
        public const double IdleSeconds = 60;

        private double _pending;
        private double _sinceInput;

        private bool Idle => _sinceInput > IdleSeconds;

        /// <summary>Passa um quadro, em segundos reais.</summary>
        public void Pass(double seconds)
        {
            _pending += seconds;
            _sinceInput += seconds;
            if (Idle) _pending = 0;
        }

        /// <summary>O jogador mexeu em alguma coisa: o tempo desde a última entrada conta, se ele não estava parado.</summary>
        public void NoteInput(GameState s)
        {
            Collect(s);
            _sinceInput = 0;
        }

        /// <summary>Soma ao save o que já passou, antes de gravar.</summary>
        public void Collect(GameState s)
        {
            if (!Idle) s.PlaySeconds += _pending;
            _pending = 0;
        }
    }
}
