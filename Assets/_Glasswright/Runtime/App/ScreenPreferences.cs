using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Framework.Input;
using Glasswright.Framework.Legibility;
using Glasswright.Framework.Rendering;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.App
{
    /// <summary>
    /// H, A09 · as opções que valem para a tela inteira, assim que mudam: cor, brilho, movimento reduzido, baixo consumo,
    /// gamepad, tamanho e fonte do texto e cursor. Quem manda na tela (a casa, o menu) chama o <see cref="Sync"/> a cada
    /// quadro. HTML: GW102.aplica, gw102_aplica.
    /// </summary>
    public sealed class ScreenPreferences : MonoBehaviour
    {
        [Header("Leitura e cursor (H, A09)")]
        [Tooltip("As classes das opções de leitura (Themes/Legibility.uss).")]
        [SerializeField] private StyleSheet _legibilitySheet;

        [Tooltip("As folhas do tamanho do texto: 125, 150, 175 e 200% (geradas; HTML: --ts).")]
        [SerializeField] private StyleSheet[] _textSizeSheets;

        [Tooltip("HTML: gw102-cur-grande, 48 px.")]
        [SerializeField] private Texture2D _largeCursor;

        [Tooltip("HTML: gw102-cur-enorme, 72 px.")]
        [SerializeField] private Texture2D _hugeCursor;

        [Tooltip("A ponta da seta em cada desenho, em px.")]
        [SerializeField] private Vector2 _largeHotspot = new Vector2(4, 2);
        [SerializeField] private Vector2 _hugeHotspot = new Vector2(6, 3);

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

        // H · a correção de cor, o brilho, o movimento reduzido e o baixo consumo (HTML: gw102_aplica, R.movReduzido, R.baixoConsumo).
        private void SyncDisplay(GameState state, IGameContent content, bool bench)
        {
            SetLowPower(OptionsCatalog.IsLowPower(state, content));
            GamepadSwitch.Set(OptionsCatalog.IsGamepadOn(state, content));
            ReducedMotion = OptionsCatalog.IsMotionReduced(state, content);
            var display = (ScreenCorrection.From(state, content), bench);
            if (!display.Equals(_display))
            {
                _display = display;
                // HTML: na bancada o filtro cobre o palco inteiro; na casa, o brilho só vale para a cena 3D.
                var panelBrightness = bench ? display.Item1.Brightness : 1;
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

        private bool _marksDocuments;

        /// <summary>O desenho do cursor; nulo no cursor do sistema (para os testes).</summary>
        internal Texture2D ShownCursor { get; private set; }

        // H, A09 · a leitura e o cursor (HTML: GW102.aplica e gw102_aplica).
        private void SyncLegibility(GameState state, IGameContent content, bool bench)
        {
            var legibility = TextLegibility.From(state, content);
            var on = !legibility.Equals(default);
            // Os documentos entram e saem com as telas: com alguma opção ligada, confere a cada quadro.
            if (on || _marksDocuments)
                LegibilityDocuments.Apply(_legibilitySheet, TextSheetOf(legibility.TextPercent), legibility, _correctedPanels, bench);
            _marksDocuments = on;

            var size = TextLegibility.CursorOf(state, content);
            var cursor = size == CursorSize.Large ? _largeCursor : size == CursorSize.Huge ? _hugeCursor : null;
            if (cursor == ShownCursor) return;
            ShowCursor(cursor, size == CursorSize.Huge ? _hugeHotspot : _largeHotspot);
        }

        private StyleSheet TextSheetOf(int percent)
        {
            var index = percent / 25 - 5;
            return index >= 0 && index < _textSizeSheets.Length ? _textSizeSheets[index] : null;
        }

        private void ShowCursor(Texture2D cursor, Vector2 hotspot)
        {
            ShownCursor = cursor;
            UnityEngine.Cursor.SetCursor(cursor, cursor != null ? hotspot : Vector2.zero, CursorMode.Auto);
        }

        private void DisposeLegibility()
        {
            if (_marksDocuments) LegibilityDocuments.Apply(_legibilitySheet, null, default, _correctedPanels, false);
            _marksDocuments = false;
            if (ShownCursor != null) ShowCursor(null, Vector2.zero);
        }

        /// <summary>Aplica as opções da partida; <paramref name="bench"/> diz se a bancada está aberta.</summary>
        internal void Sync(GameState state, IGameContent content, bool bench)
        {
            SyncDisplay(state, content, bench);
            SyncLegibility(state, content, bench);
        }

        private void OnDestroy()
        {
            DisposeDisplay();
            DisposeLegibility();
        }
    }
}
