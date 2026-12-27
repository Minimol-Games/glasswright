using Glasswright.Core.Options;
using UnityEngine;

namespace Glasswright.App.House
{
    // H · o aviso que sugere o baixo consumo quando a bancada fica lenta (HTML: _e, avisos.quedaQuadros).
    public sealed partial class HouseBootstrap
    {
        private readonly LowPowerHint _lowPowerHint = new LowPowerHint();

        // HTML: navigator.webdriver não vigia; aqui é o Editor, cuja lentidão não é a do jogo.
        private void UpdateLowPowerHint()
        {
            if (!Application.isEditor) WatchFrameRate(Time.unscaledDeltaTime);
        }

        internal void WatchFrameRate(float dt)
        {
            if (Bench == null || !_lowPowerHint.Advance(State, _content, dt)) return;
            Bench.ShowActionNotice("bench.aviso.lento", "sol", "bench.aviso.lento.ligar", LowPowerHint.NoticeSeconds,
                TurnOnLowPower);
            _ = SaveNow();
        }

        private void TurnOnLowPower()
        {
            OptionsFlow.SetOption(State, _content, OptionsCatalog.LowPower, "ligado");
            if (Bench == null) return;
            Bench.SetLowPower(true);
            Bench.ShowNotice("bench.aviso.lento.ligado", "check");
        }
    }
}
