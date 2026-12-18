using Glasswright.Framework.Bench;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D13 · o rótulo "VIDROS" da tampa da caixa de vidros (HTML: _desenharCaixaVidros, o fillText na tampa), na escala
    /// do zoom da mesa e com o alfa da tampa. O texto vem da tabela UI (bench.box.glass).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchBoxLabelView : MonoBehaviour, IBenchBoxLabel
    {
        private const string HiddenClass = "gw-caixa-escondido";

        // A descida da DM Sans abaixo da linha de base, em px do corpo de 22 (o pé da caixa do texto fica nela).
        private const float Descent = 5;

        [SerializeField] private UIDocument _document;

        [Tooltip("A tabela dos textos (UI): bench.box.glass.")]
        [SerializeField] private LocalizedStringTable _texts;

        private VisualElement _root, _stage;
        private Label _label;
        private StringTable _table;

        /// <summary>O rótulo está à vista (para os testes).</summary>
        public bool Shown => _label != null && !_label.ClassListContains(HiddenClass);

        /// <summary>O texto do rótulo (para os testes).</summary>
        public string LabelText => _label?.text;

        /// <summary>A opacidade do rótulo (para os testes).</summary>
        public float LabelAlpha => _label?.resolvedStyle.opacity ?? 0;

        private void OnEnable()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _root = _document.rootVisualElement?.Q("caixa-root");
            if (_root == null) return;
            _stage = _root.Q("caixa-stage");
            _label = _root.Q<Label>("caixa-label");
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged += OnTable;
        }

        private void OnDisable()
        {
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged -= OnTable;
        }

        private void OnTable(StringTable table)
        {
            _table = table;
            if (_label != null) _label.text = _table?.GetEntry("bench.box.glass")?.GetLocalizedString() ?? "";
        }

        /// <inheritdoc />
        public void Show(double2 baseline, float scale, float alpha)
        {
            if (_label == null) return;
            var shown = alpha > 0;
            _label.EnableInClassList(HiddenClass, !shown);
            if (!shown) return;
            var s = _label.style;
            s.left = (float)baseline.x;
            s.top = (float)baseline.y + Descent * scale;
            s.scale = new Scale(new Vector3(scale, scale, 1));
            s.opacity = alpha;
        }

        // A tela lógica de 1920 × 1080 cabe na janela (como as barras da mesa).
        private void Fit()
        {
            var size = _root.layout.size;
            if (size.x <= 0 || size.y <= 0) return;
            var k = Mathf.Min(size.x / 1920f, size.y / 1080f);
            _stage.style.scale = new Scale(new Vector3(k, k, 1));
            _stage.style.left = (size.x - 1920 * k) / 2;
            _stage.style.top = (size.y - 1080 * k) / 2;
        }
    }
}
