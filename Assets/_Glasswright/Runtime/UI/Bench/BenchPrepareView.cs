using System;
using Glasswright.Framework.Bench;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D03 · a tela do preparar (HTML: ts e a camada .t06-prep): "Bandeja de limpeza" sobre a bandeja, "Peças limpas"
    /// sobre a vaga das limpas, o "Limpar tudo" (só com a limpeza rápida) e o "Montar já". Os textos vêm da tabela UI
    /// (bench.prep.*). A bancada manda o mesmo estado a cada quadro; a tela só muda quando ele muda.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchPrepareView : MonoBehaviour, IBenchPrepare
    {
        private const string HiddenClass = "gw-prep-escondido";

        [SerializeField] private UIDocument _document;

        [Tooltip("A tabela dos textos (UI): bench.prep.*.")]
        [SerializeField] private LocalizedStringTable _texts;

        private VisualElement _root, _stage;
        private Label _trayLabel, _cleanLabel;
        private Button _cleanAll, _assemble;
        private StringTable _table;
        private (bool shown, bool tray, bool cleanAll) _state;

        /// <inheritdoc />
        public event Action CleanAllPressed;

        /// <inheritdoc />
        public event Action AssemblePressed;

        /// <summary>A tela está à vista (para os testes).</summary>
        public bool Shown => _state.shown && _root != null && !_root.ClassListContains(HiddenClass);

        /// <summary>O texto de um elemento à vista (para os testes); null escondido ou vazio.</summary>
        public string TextOf(string name)
        {
            var e = _root?.Q(name);
            for (var a = e; a != null; a = a.parent)
                if (a.resolvedStyle.display == DisplayStyle.None || a.ClassListContains(HiddenClass)) return null;
            return e is TextElement t && !string.IsNullOrEmpty(t.text) ? t.text : null;
        }

        /// <summary>O "Limpar tudo" (para os testes).</summary>
        public Button CleanAllButton => _cleanAll;

        /// <summary>O "Montar já" (para os testes).</summary>
        public Button AssembleButton => _assemble;

        /// <summary>O texto da chave na língua atual, ou null enquanto a tabela não carregou.</summary>
        public string Text(string key) => _table?.GetEntry(key)?.GetLocalizedString();

        private void OnEnable()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _root = _document.rootVisualElement?.Q("prep-root");
            if (_root == null) return;
            _stage = _root.Q("prep-stage");
            _trayLabel = _root.Q<Label>("prep-tray");
            _cleanLabel = _root.Q<Label>("prep-clean");
            _cleanAll = _root.Q<Button>("prep-clean-all");
            _assemble = _root.Q<Button>("prep-assemble");
            _cleanAll.clicked += OnCleanAll;
            _assemble.clicked += OnAssemble;
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged += OnTable;
            Refresh();
        }

        private void OnDisable()
        {
            if (_cleanAll != null) _cleanAll.clicked -= OnCleanAll;
            if (_assemble != null) _assemble.clicked -= OnAssemble;
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged -= OnTable;
        }

        private void OnTable(StringTable table)
        {
            _table = table;
            Refresh();
        }

        private void OnCleanAll() => CleanAllPressed?.Invoke();

        private void OnAssemble() => AssemblePressed?.Invoke();

        /// <inheritdoc />
        public void Show(bool shown, bool tray, bool cleanAll)
        {
            var state = (shown, shown && tray, shown && tray && cleanAll);
            if (state == _state) return;
            _state = state;
            Refresh();
        }

        private void Refresh()
        {
            if (_root == null) return;
            _root.EnableInClassList(HiddenClass, !_state.shown);
            // HTML: .rot em caixa alta (text-transform: uppercase).
            _trayLabel.text = (Text("bench.prep.tray") ?? "").ToUpperInvariant();
            _cleanLabel.text = (Text("bench.prep.clean") ?? "").ToUpperInvariant();
            _cleanAll.text = Text("bench.prep.cleanAll") ?? "";
            _assemble.text = Text("bench.prep.assembleNow") ?? "";
            _trayLabel.style.display = _state.tray ? DisplayStyle.Flex : DisplayStyle.None;
            _cleanLabel.style.display = _state.tray ? DisplayStyle.Flex : DisplayStyle.None;
            _cleanAll.style.display = _state.cleanAll ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // A tela lógica de 1920 × 1080 cabe na janela (como a barra do topo e a de fases).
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
