using System.Collections.Generic;
using Glasswright.Core.Options;
using Glasswright.Framework.Input;
using Glasswright.Framework.Rendering;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.App.House
{
    // H · a correção de cor, o brilho, o movimento reduzido e o baixo consumo, assim que a opção muda (HTML: gw102_aplica,
    // R.movReduzido e R.baixoConsumo).
    public sealed partial class HouseBootstrap
    {
        [Header("Imagem e movimento (H)")]
        [Tooltip("Um documento de cada PanelSettings: a correção vale para o painel inteiro.")]
        [SerializeField] private UIDocument[] _correctedPanels = new UIDocument[0];

        [Tooltip("O filtro dos painéis (PanelCorrection).")]
        [SerializeField] private FilterFunctionDefinition _panelCorrection;

        private (ScreenCorrection Correction, bool Bench)? _display;
        private bool _filtersPanels;
        private int _normalVSync;

        // HTML: _r, no baixo consumo o quadro só anda depois de 1/31 s.
        internal const int LowPowerFrameRate = 30;

        /// <summary>A correção à vista (para os testes).</summary>
        internal ScreenCorrection ShownCorrection => _display?.Correction ?? ScreenCorrection.None;

        internal bool ReducedMotion { get; private set; }

        internal bool LowPower { get; private set; }

        // O vSync manda no targetFrameRate, então sai enquanto o limite vale.
        private void SetLowPower(bool on)
        {
            if (on == LowPower) return;
            LowPower = on;
            if (on) _normalVSync = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = on ? 0 : _normalVSync;
            Application.targetFrameRate = on ? LowPowerFrameRate : -1;
        }

        private void SyncDisplay()
        {
            SetLowPower(OptionsCatalog.IsLowPower(State, _content));
            GamepadSwitch.Set(OptionsCatalog.IsGamepadOn(State, _content));
            var reduced = OptionsCatalog.IsMotionReduced(State, _content);
            if (reduced != ReducedMotion)
            {
                ReducedMotion = reduced;
                if (_characters != null) _characters.ReducedMotion = reduced;
                if (_glassCo != null) _glassCo.ReducedMotion = reduced;
                _house.HoldDust(reduced);
            }
            var display = (ScreenCorrection.From(State, _content), BenchOpen);
            if (!display.Equals(_display))
            {
                _display = display;
                // HTML: na bancada o filtro cobre o palco inteiro; na casa, o brilho só vale para a cena 3D.
                var panelBrightness = BenchOpen ? display.Item1.Brightness : 1;
                ScreenCorrectionGlobals.Set(display.Item1, panelBrightness);
                var on = display.Item1.CorrectsColor || panelBrightness != 1;
                if (_filtersPanels && !on) FilterPanels(false);
                _filtersPanels = on;
            }
            // Os documentos entram e saem do painel com as telas e com a bancada.
            if (_filtersPanels) FilterPanels(true);
        }

        // Em cada documento, e não na raiz do painel: com o filtro na raiz, o UI Toolkit (6000.6.11f1) dá erro ao tirá-lo.
        private void FilterPanels(bool on)
        {
            foreach (var document in _correctedPanels)
            {
                var root = document != null ? document.rootVisualElement?.panel?.visualTree : null;
                if (root == null) continue;
                for (var i = 0; i < root.childCount; i++)
                {
                    var style = root[i].style;
                    if (on == (style.filter.keyword == StyleKeyword.Undefined && style.filter.value != null)) continue;
                    style.filter = on ? PanelFilter : new StyleList<FilterFunction>(StyleKeyword.Null);
                }
            }
        }

        private StyleList<FilterFunction> PanelFilter =>
            new StyleList<FilterFunction>(new List<FilterFunction> { new FilterFunction(_panelCorrection) });

        private void DisposeDisplay()
        {
            _display = null;
            GamepadSwitch.Set(true);
            SetLowPower(false);
            ScreenCorrectionGlobals.Set(ScreenCorrection.None, 1);
            if (_filtersPanels) FilterPanels(false);
            _filtersPanels = false;
        }
    }
}
