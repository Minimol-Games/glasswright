using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Bench;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D08 · a lupa da mesa (F11; HTML: Cs e ftq_etiquetaLupa): o círculo de 130 px com a imagem aumentada que a mesa
    /// renderiza, o aro escuro e o claro por dentro, e embaixo a etiqueta de papel com o vidro e a cor, presa à tela. O
    /// palco de 1920 × 1080 px lógicos fica no centro do painel, na maior escala que cabe, como a mesa.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchMagnifierView : MonoBehaviour, IBenchMagnifier
    {
        private const string Hidden = "gw-escondido";

        [SerializeField] private UIDocument _document;

        [Tooltip("A tabela UI, com as chaves bench.magnifier.*.")]
        [SerializeField] private LocalizedStringTable _texts;

        private VisualElement _root, _stage, _lens, _ring, _tag;
        private Label _tagText;
        private StringTable _table;
        private Vector2 _center;

        /// <summary>Para os testes: o texto da etiqueta à vista, ou null.</summary>
        public string LabelShown => _tag == null || _tag.ClassListContains(Hidden) ? null : _tagText.text;

        /// <summary>Para os testes: a lupa está à vista.</summary>
        public bool LensShown => _ring != null && !_ring.ClassListContains(Hidden);

        /// <summary>Para os testes: o centro da lupa, em px da tela lógica.</summary>
        public Vector2 Center => _center;

        private void OnEnable()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _root = _document.rootVisualElement?.Q("lupa-root");
            if (_root == null) return;
            _stage = _root.Q("lupa-stage");
            _ring = _root.Q("lupa");
            _lens = _root.Q("lupa-lens");
            _tag = _root.Q("lupa-tag");
            _tagText = _root.Q<Label>("lupa-tag-text");
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            _tag.RegisterCallback<GeometryChangedEvent>(_ => PlaceTag());
            if (_texts != null) _texts.TableChanged += OnTable;
        }

        private void OnDisable()
        {
            if (_texts != null) _texts.TableChanged -= OnTable;
        }

        private void OnTable(StringTable table) => _table = table;

        /// <inheritdoc />
        public void Show(Texture lens, Vector2 center, string label)
        {
            if (_root == null) OnEnable();
            if (_root == null) return;
            var on = lens != null;
            _ring.EnableInClassList(Hidden, !on);
            _tag.EnableInClassList(Hidden, !on || string.IsNullOrEmpty(label));
            if (!on) return;
            _center = center;
            _ring.style.left = center.x;
            _ring.style.top = center.y;
            if (lens is RenderTexture rt) _lens.style.backgroundImage = Background.FromRenderTexture(rt);
            else if (lens is Texture2D t) _lens.style.backgroundImage = new StyleBackground(t);
            _lens.MarkDirtyRepaint();
            if (string.IsNullOrEmpty(label)) return;
            if (_tagText.text != label) _tagText.text = label;
            PlaceTag();
        }

        /// <inheritdoc />
        public string Label(string glass, string family)
        {
            var name = Text("bench.magnifier.glass." + glass) ?? glass;
            if (family == null) return name;
            var color = Text("bench.magnifier.color." + family);
            return color == null ? name : name + " · " + color;
        }

        // HTML: ftq_etiqueta, x preso a 12 px das bordas pela largura medida; y entre 120 e 1040.
        private void PlaceTag()
        {
            if (_tag == null || _tag.ClassListContains(Hidden)) return;
            var w = _tag.resolvedStyle.width;
            if (float.IsNaN(w) || w <= 0) w = (float)TableMagnifier.LabelPadding;
            var at = TableMagnifier.LabelCenter(new double2(_center.x, _center.y),
                math.max(0, w - TableMagnifier.LabelPadding));
            _tag.style.left = (float)at.x;
            _tag.style.top = (float)at.y;
        }

        private string Text(string key)
        {
            var entry = _table?.GetEntry(key);
            return entry?.GetLocalizedString();
        }

        // A tela de 1920 × 1080 no centro do painel, na maior escala que cabe (como a mesa).
        private void Fit()
        {
            var size = _root.layout.size;
            if (size.x <= 0 || size.y <= 0) return;
            var s = Mathf.Min(size.x / 1920f, size.y / 1080f);
            _stage.style.scale = new Scale(new Vector3(s, s, 1));
            _stage.style.left = (size.x - 1920 * s) / 2;
            _stage.style.top = (size.y - 1080 * s) / 2;
        }
    }
}
