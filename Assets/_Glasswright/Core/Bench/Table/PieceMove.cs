using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · uma peça indo de um ponto a outro da mesa (HTML: mover, peca.anim = { x0, y0, x1, y1, t: −atraso, dur }).
    /// Os tweens entram na Fase 4; até lá a peça vai direto para <see cref="To"/>, e o movimento guarda os tempos do
    /// HTML para depois.
    /// </summary>
    public readonly struct PieceMove
    {
        /// <summary>Duração padrão do mover (HTML: .38 s).</summary>
        public const double DefaultDuration = .38;

        public PieceMove(double2 from, double2 to, double duration = DefaultDuration, double delay = 0)
        {
            From = from;
            To = to;
            Duration = duration;
            Delay = delay;
        }

        public double2 From { get; }
        public double2 To { get; }

        /// <summary>Segundos do movimento (HTML: dur).</summary>
        public double Duration { get; }

        /// <summary>Segundos de espera antes de começar (HTML: t = −atraso).</summary>
        public double Delay { get; }
    }
}
