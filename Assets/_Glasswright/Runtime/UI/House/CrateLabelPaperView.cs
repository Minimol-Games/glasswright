using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C15 · a etiqueta do caixote, com três linhas à mão: para quem vai, de onde vem e o que leva; a do caixote de Bath
    /// fica em branco. HTML: Mf(n, 300, 150, i) na textura etx.
    /// </summary>
    public sealed class CrateLabelPaperView : MonoBehaviour
    {
        private const int Width = 300;
        private const int Height = 150;
        private const int Lines = 3;

        [SerializeField] private UIDocument _document;

        [Tooltip("A folha pregada no caixote.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("Pixels da textura por pixel do canvas do HTML.")]
        [SerializeField, Range(1f, 3f)] private float _pixelRatio = 2f;

        private PaperTexture _paperTexture;
        private IReadOnlyList<string> _lines = Array.Empty<string>();

        /// <summary>As linhas da etiqueta (testes).</summary>
        internal IReadOnlyList<string> Shown => _lines;

        private void Awake()
        {
            if (_document.panelSettings != null)
                _paperTexture = new PaperTexture(_document, _sheet, Width, Height, _pixelRatio, "CrateLabelPaper");
        }

        // O painel é refeito quando o caixote volta a aparecer.
        private void OnEnable() => Fill();

        private void OnDestroy() => _paperTexture?.Release();

        /// <summary>Escreve a etiqueta; sem linhas, só o papel com a moldura.</summary>
        public void Show(IReadOnlyList<string> lines)
        {
            _lines = lines ?? Array.Empty<string>();
            Fill();
        }

        private void Fill()
        {
            var root = _document.rootVisualElement;
            if (root == null) return;
            for (var i = 0; i < Lines; i++)
            {
                var line = root.Q<Label>("etiqueta-" + i);
                if (line != null) line.text = i < _lines.Count ? _lines[i] : "";
            }
        }
    }
}
