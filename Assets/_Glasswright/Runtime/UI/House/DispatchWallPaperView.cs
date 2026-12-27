using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C03 · as etiquetas de papel do muro dos despachos: um painel de UI Toolkit com doze etiquetas de 256 × 128 numa
    /// textura só, e cada folha colada no tijolo mostra a sua. HTML: NV.muroSync.
    /// </summary>
    public sealed class DispatchWallPaperView : MonoBehaviour
    {
        private const int LabelWidth = 256;
        private const int LabelHeight = 128;
        private const int Columns = 4;
        private const int Rows = 3;
        private const string TwoLinesClass = "gw-despacho--duas";
        private const string Separator = " \u00B7 ";

        [SerializeField] private UIDocument _document;

        [Tooltip("As folhas coladas no tijolo, na ordem em que os caixotes saem.")]
        [SerializeField] private Renderer[] _labels = new Renderer[0];

        [Tooltip("Pixels da textura por pixel do canvas do HTML.")]
        [SerializeField, Range(1f, 3f)] private float _pixelRatio = 2f;

        private PaperTexture _paperTexture;
        private IReadOnlyList<string> _places = Array.Empty<string>();

        public RenderTexture Texture => _paperTexture?.Texture;

        /// <summary>Quantas etiquetas estão no muro.</summary>
        public int Shown => Mathf.Min(_places.Count, _labels.Length);

        private void Awake()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            if (_document.panelSettings == null) return;
            _paperTexture = new PaperTexture(_document, null, LabelWidth * Columns, LabelHeight * Rows, _pixelRatio, "DispatchWallPaper");
            for (var i = 0; i < _labels.Length; i++) Crop(_labels[i], i);
        }

        // O painel é refeito quando o cômodo volta a ser ligado.
        private void OnEnable() => Fill();

        private void OnDestroy() => _paperTexture?.Release();

        /// <summary>Cola uma etiqueta para cada lugar; "Bath · Galeria Pembroke" ocupa duas linhas.</summary>
        public void Show(IReadOnlyList<string> places)
        {
            _places = places ?? Array.Empty<string>();
            for (var i = 0; i < _labels.Length; i++) _labels[i].gameObject.SetActive(i < _places.Count);
            Fill();
        }

        private void Fill()
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root == null) return;
            for (var i = 0; i < Shown; i++)
            {
                var label = root.Q("despacho-" + i);
                var lines = (_places[i] ?? "").Split(new[] { Separator }, StringSplitOptions.None);
                label.Q<Label>("despacho-lugar").text = lines[0];
                label.Q<Label>("despacho-detalhe").text = lines.Length > 1 ? lines[1] : "";
                label.EnableInClassList(TwoLinesClass, lines.Length > 1);
            }
        }

        /// <summary>As linhas de uma etiqueta (testes), separadas por "|".</summary>
        internal string TextOf(int index)
        {
            var label = _document.rootVisualElement.Q("despacho-" + index);
            var detail = label.Q<Label>("despacho-detalhe").text;
            return label.Q<Label>("despacho-lugar").text + (detail.Length > 0 ? "|" + detail : "");
        }

        // A parte da textura que a folha mostra; o y da textura sobe e o do painel desce.
        private void Crop(Renderer sheet, int index)
        {
            var block = new MaterialPropertyBlock();
            block.SetTexture("_BaseMap", Texture);
            block.SetVector("_BaseMap_ST", new Vector4(1f / Columns, 1f / Rows, (float)(index % Columns) / Columns,
                1 - (float)(index / Columns + 1) / Rows));
            sheet.SetPropertyBlock(block);
        }
    }
}
