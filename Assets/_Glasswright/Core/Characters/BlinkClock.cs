using System;

namespace Glasswright.Core.Characters
{
    /// <summary>
    /// F01 · o piscar: 120 ms de olhos fechados a cada 3 a 6 s; uma vez em quatro vem uma segunda piscada, 160 ms depois,
    /// de 110 ms. O primeiro piscar vem de 1,2 a 3,7 s depois de a figura entrar. HTML: GWRET.montaFull (blink).
    /// </summary>
    public sealed class BlinkClock
    {
        public const double ClosedSeconds = 0.12;
        public const double SecondBlinkDelay = 0.16;
        public const double SecondClosedSeconds = 0.11;
        public const double SecondBlinkChance = 0.25;

        private readonly Func<double> _random;
        private double _blinkAt;
        private double _nextAt;
        private bool _double;

        /// <param name="random">Sorteio de 0 (inclusive) a 1.</param>
        public BlinkClock(Func<double> random) => _random = random ?? throw new ArgumentNullException(nameof(random));

        /// <summary>A figura entrou agora.</summary>
        public void Start(double now)
        {
            _blinkAt = double.NegativeInfinity;
            _nextAt = now + 1.2 + _random() * 2.5;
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
