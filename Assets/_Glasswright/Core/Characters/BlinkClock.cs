using System;

namespace Glasswright.Core.Characters
{
    /// <summary>
    /// F01 · o piscar: 120 ms de olhos fechados a cada 3 a 6 s; uma vez em quatro vem uma segunda piscada, 160 ms depois,
    /// de 110 ms. O primeiro piscar vem de 1,2 a 3,7 s depois de a figura entrar, ou de 1,5 a 4 s no retrato de busto.
    /// HTML: GWRET.montaFull e GWRET.monta (blink).
    /// </summary>
    public sealed class BlinkClock
    {
        public const double ClosedSeconds = 0.12;
        public const double SecondBlinkDelay = 0.16;
        public const double SecondClosedSeconds = 0.11;
        public const double SecondBlinkChance = 0.25;
        public const double FirstBlinkFigure = 1.2;
        public const double FirstBlinkBust = 1.5;

        private readonly Func<double> _random;
        private double _blinkAt;
        private double _nextAt;
        private bool _double;

        /// <param name="random">Sorteio de 0 (inclusive) a 1.</param>
        public BlinkClock(Func<double> random) => _random = random ?? throw new ArgumentNullException(nameof(random));

        /// <summary>A figura entrou agora.</summary>
        /// <param name="first">O mínimo até o primeiro piscar.</param>
        public void Start(double now, double first = FirstBlinkFigure)
        {
            _blinkAt = double.NegativeInfinity;
            _nextAt = now + first + _random() * 2.5;
        }

        /// <summary>Os olhos estão fechados neste instante. O tempo só anda para a frente.</summary>
        public bool IsClosed(double now)
        {
            if (now >= _nextAt)
            {
                _blinkAt = now;
                _double = _random() < SecondBlinkChance;
                _nextAt = now + 3 + _random() * 3;
            }
            var t = now - _blinkAt;
            if (t < ClosedSeconds) return true;
            const double second = ClosedSeconds + SecondBlinkDelay;
            return _double && t >= second && t < second + SecondClosedSeconds;
        }
    }
}
