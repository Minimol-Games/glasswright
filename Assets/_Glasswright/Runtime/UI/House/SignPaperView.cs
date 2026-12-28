using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C01, C02, C03 · uma placa da casa com o texto na língua do jogo: o painel de UI Toolkit é o canvas do HTML (yf, ft)
    /// e vai nas faces da tábua. A placa da porta da rua tem dois lados, FECHADO e ABERTO (HTML: gwPlacaM).
    /// </summary>
    public sealed class SignPaperView : MonoBehaviour
    {
        private const string OpenClass = "gw-placa--aberta";

        [SerializeField] private UIDocument _document;

        [Tooltip("As faces da tábua que mostram o texto.")]
        [SerializeField] private Renderer[] _faces = new Renderer[0];

        [Tooltip("O canvas do HTML, em pixels.")]
        [SerializeField] private Vector2Int _canvas = new Vector2Int(512, 146);

        [Tooltip("Pixels da textura por pixel do canvas do HTML.")]
        [SerializeField, Range(1f, 3f)] private float _pixelRatio = 2f;

        [Tooltip("A classe USS com as medidas e as cores desta placa.")]
        [SerializeField] private string _style = "";

        [Tooltip("O texto; na placa da porta, o de fechado e o de aberto.")]
        [SerializeField] private LocalizedString[] _texts = new LocalizedString[0];

        [Tooltip("A segunda linha, menor. Vazia quando não há.")]
        [SerializeField] private LocalizedString _detail;

        private PaperTexture _paperTexture;
        private LocalizedString _bound;
        private bool _open;

        /// <summary>A placa da porta mostra o lado de aberto.</summary>
        public bool Open
        {
            get => _open;
            set
            {
                if (_open == value) return;
                _open = value;
                if (isActiveAndEnabled) Bind();
            }
        }

        public RenderTexture Texture => _paperTexture?.Texture;

        /// <summary>O texto na placa (testes).</summary>
        internal string Shown => Find("placa-texto")?.text;

        private void Awake()
        {
            if (_document.panelSettings == null) return;
            _paperTexture = new PaperTexture(_document, null, _canvas.x, _canvas.y, _pixelRatio, name);
            var block = new MaterialPropertyBlock();
            block.SetTexture("_BaseMap", Texture);
            block.SetTexture("_EmissionMap", Texture);
            foreach (var face in _faces) face.SetPropertyBlock(block);
        }

        // O painel é refeito quando o cômodo volta a ser ligado, e o texto segue a língua.
        private void OnEnable()
        {
            Bind();
            if (_detail != null && !_detail.IsEmpty) _detail.StringChanged += ShowDetail;
        }

        private void OnDisable()
        {
            Unbind();
            if (_detail != null && !_detail.IsEmpty) _detail.StringChanged -= ShowDetail;
        }

        private void OnDestroy() => _paperTexture?.Release();

        private void Bind()
        {
            Unbind();
            var root = _document.rootVisualElement?.Q("placa");
            if (root == null || _texts.Length == 0) return;
            if (!string.IsNullOrEmpty(_style)) root.AddToClassList(_style);
            root.EnableInClassList(OpenClass, _open);
            _bound = _texts[Math.Min(_open ? 1 : 0, _texts.Length - 1)];
            _bound.StringChanged += ShowText;
        }

        private void Unbind()
        {
            if (_bound != null) _bound.StringChanged -= ShowText;
            _bound = null;
        }

        private void ShowText(string text) => Set("placa-texto", text);

        private void ShowDetail(string text) => Set("placa-detalhe", text);

        private void Set(string label, string text)
        {
            var target = Find(label);
            if (target != null) target.text = text;
        }

        private Label Find(string label) => _document.rootVisualElement?.Q<Label>(label);
    }
}
