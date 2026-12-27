using Glasswright.Core.Options;
using Glasswright.Framework.Legibility;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.App.House
{
    // H, A09 · o tamanho do texto, a letra de forma, o espaço, o fundo do texto e o tamanho do cursor (HTML: GW102.aplica e gw102_aplica).
    public sealed partial class HouseBootstrap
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

        private bool _marksDocuments;

        /// <summary>O desenho do cursor; nulo no cursor do sistema (para os testes).</summary>
        internal Texture2D ShownCursor { get; private set; }

        private void SyncLegibility()
        {
            var legibility = TextLegibility.From(State, _content);
            var on = !legibility.Equals(default);
            // Os documentos entram e saem com as telas: com alguma opção ligada, confere a cada quadro.
            if (on || _marksDocuments)
                LegibilityDocuments.Apply(_legibilitySheet, TextSheetOf(legibility.TextPercent), legibility, _correctedPanels, BenchOpen);
            _marksDocuments = on;

            var size = TextLegibility.CursorOf(State, _content);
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
    }
}
