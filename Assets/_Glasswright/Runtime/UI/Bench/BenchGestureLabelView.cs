using Glasswright.Core.Bench.Table;
using Glasswright.Core.Options;
using Glasswright.Framework.Bench;
using Glasswright.Framework.Input;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D10 · o rótulo do girar (HTML: A5.desenhar, a pílula acima do arco): "R · botão direito" no teclado e mouse e
    /// "LB · RB" no gamepad, na escala do zoom da mesa e com o alfa da mão. O texto do teclado vem da tabela UI
    /// (bench.gesture.rotate).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchGestureLabelView : MonoBehaviour, IBenchGestureLabel, IKeyLabels
    {
        private const string HiddenClass = "gw-girar-escondido";

        [SerializeField] private UIDocument _document;

        [Tooltip("A tabela dos textos (UI): bench.gesture.rotate.")]
        [SerializeField] private LocalizedStringTable _texts;

        private VisualElement _root, _stage;
        private Label _pill;
        private StringTable _table;
        private bool _gamepad;

        /// <summary>A pílula está à vista (para os testes).</summary>
        public bool Shown => _pill != null && !_pill.ClassListContains(HiddenClass);

        /// <summary>O texto da pílula (para os testes).</summary>
        public string PillText => _pill?.text;

        /// <summary>O texto da chave na língua atual, ou null enquanto a tabela não carregou.</summary>
        public string Text(string key, params object[] args) => _table?.GetEntry(key)?.GetLocalizedString(args);

        private void OnEnable()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _root = _document.rootVisualElement?.Q("girar-root");
            if (_root == null) return;
            _stage = _root.Q("girar-stage");
            _pill = _root.Q<Label>("girar-pill");
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged += OnTable;
            UpdateText();
        }

        private void OnDisable()
        {
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged -= OnTable;
        }

        private void OnTable(StringTable table)
        {
            _table = table;
            UpdateText();
        }

        /// <inheritdoc />
        public void Show(double2 center, float scale, float alpha, bool gamepad)
        {
            if (_pill == null) return;
            if (gamepad != _gamepad)
            {
                _gamepad = gamepad;
                UpdateText();
            }
            var shown = alpha > 0;
            _pill.EnableInClassList(HiddenClass, !shown);
            if (!shown) return;
            var s = _pill.style;
            s.left = (float)center.x;
            s.top = (float)center.y;
            s.scale = new Scale(new Vector3(scale, scale, 1));
            s.opacity = alpha;
        }

        private void UpdateText()
        {
            if (_pill == null) return;
            var key = _keys != null ? _keys.Relabel(GestureLabel.RotateKey) : GestureLabel.RotateKey;
            _pill.text = GestureLabel.FixedText(_gamepad) ?? Text("bench.gesture.rotate", key) ?? key;
        }

        private ShortcutLabels _keys;

        /// <inheritdoc />
        public void SetKeyLabels(ShortcutLabels labels)
        {
            _keys = labels;
            UpdateText();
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
