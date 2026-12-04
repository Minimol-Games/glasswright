using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · a peça assentando no lugar depois do encaixe (HTML: _assentar, peca.settle). Puxão: a peça vai de
    /// <see cref="From"/> ao alvo com aceleração (k = t², t = tempo/puxão) e o ângulo vai à volta inteira mais
    /// próxima; quique: a escala cai até 2% e volta (1 − ,02·sen(π·t)). Com movimento reduzido os dois tempos são 0 e
    /// a peça assenta na hora.
    /// </summary>
    public readonly struct PieceSettle
    {
        /// <summary>Segundos do puxão até o alvo (HTML: .12).</summary>
        public const double PullTime = .12;

        /// <summary>Segundos do quique (HTML: .2).</summary>
        public const double BounceTime = .2;

        /// <summary>Quanto a escala cai no quique (HTML: .02).</summary>
        public const double BounceDepth = .02;

        public PieceSettle(double2 from, double fromAngle, bool reducedMotion, double delay = 0)
        {
            Delay = delay;
            From = from;
            FromAngle = fromAngle;
            Pull = reducedMotion ? 0 : PullTime;
            Bounce = reducedMotion ? 0 : BounceTime;
        }

        /// <summary>Segundos antes de começar, na cascata de um bloco (HTML: settle.t = −atraso).</summary>
        public double Delay { get; }

        /// <summary>Onde a peça estava ao encaixar (HTML: x0, y0).</summary>
        public double2 From { get; }

        /// <summary>Ângulo ao encaixar (HTML: a0).</summary>
        public double FromAngle { get; }

        /// <summary>Segundos do puxão (HTML: puxao).</summary>
        public double Pull { get; }

        /// <summary>Segundos do quique (HTML: quique).</summary>
        public double Bounce { get; }

        /// <summary>Duração inteira (HTML: dur = puxão + quique + ,001).</summary>
        public double Duration => Pull + Bounce + .001;

        /// <summary>Ângulo em que a peça assenta: a volta inteira mais próxima (HTML: Math.round(a0/2π)·2π).</summary>
        public double FinalAngle => math.floor(FromAngle / (2 * math.PI_DBL) + .5) * (2 * math.PI_DBL);
    }
}
