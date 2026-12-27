using System;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Options
{
    /// <summary>
    /// H · quando sugerir o modo de baixo consumo (HTML: _e, com o T7 do _r): uma vez por jogo, depois de 10 s abaixo
    /// de 40 quadros por segundo, sem contar os 8 primeiros segundos; o tempo acima do limite desconta em dobro.
    /// </summary>
    public sealed class LowPowerHint
    {
        /// <summary>Quanto o aviso fica à vista, em segundos (HTML: 12e3).</summary>
        public const double NoticeSeconds = 12;

        private const double WarmUpSeconds = 8;
        private const double SlowSeconds = 10;
        private const double MinFps = 40;
        private const double MaxStep = .1;

        private double _watched, _slow;

        /// <summary>Os quadros por segundo, suavizados (HTML: T7).</summary>
        public double Fps { get; private set; } = 60;

        /// <summary>
        /// Anda um quadro de <paramref name="dt"/> segundos. Devolve true no quadro em que o aviso deve aparecer, e o
        /// jogo guarda que já sugeriu.
        /// </summary>
        public bool Advance(GameState s, IGameContent c, double dt)
        {
            dt = Math.Min(dt, MaxStep);
            if (dt <= 0) return false;
            Fps = Fps * .92 + 1 / dt * .08;
            if (s.LowPowerSuggested || OptionsCatalog.IsLowPower(s, c))
            {
                _slow = 0;
                return false;
            }
            _watched += dt;
            if (_watched < WarmUpSeconds) return false;
            _slow = Fps < MinFps ? _slow + dt : Math.Max(0, _slow - dt * 2);
            if (_slow < SlowSeconds) return false;
            s.LowPowerSuggested = true;
            return true;
        }
    }
}
