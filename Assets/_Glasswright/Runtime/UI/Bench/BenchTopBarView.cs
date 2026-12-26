using System;
using System.Globalization;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Bench;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D11 · a barra do topo da mesa (HTML: .t06-topo, T2 e Y2): o nome do vitral, "Modo livre · corte · peças", o
    /// relógio da mesa (some com um clique e vira "Tempo") e o contador "colocadas de total", com "N já no lugar" no
    /// restauro parcial. Os textos vêm da tabela UI (bench.top.*, glass.name.*, bench.cut.name.*, bench.end.piece(s)).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchTopBarView : MonoBehaviour, IBenchTopBar
    {
        private const string HiddenClass = "gw-topo-escondido";

        [SerializeField] private UIDocument _document;

        [Tooltip("A tabela dos textos (UI): bench.top.*, glass.name.*, bench.cut.name.* e bench.end.piece(s).")]
        [SerializeField] private LocalizedStringTable _texts;

        private VisualElement _root, _stage, _counter;
        private Label _title, _line, _count, _inPlace;
        private Button _clock;
        private StringTable _table;

        private string _glassId, _cut, _orderTitle, _client;
        private int _pieces;
        private TableCounter _counterValue;
        private bool _counterShown;
        private int _seconds = -1;
        private bool _clockShown, _clockHidden;

        /// <inheritdoc />
        public event Action ClockPressed;

        /// <summary>A barra está à vista (para os testes).</summary>
        public bool Shown => _glassId != null && _root != null && !_root.ClassListContains(HiddenClass);

        /// <summary>O botão do relógio (para os testes).</summary>
        public Button ClockButton => _clock;

        /// <summary>O texto de um elemento (para os testes); null escondido ou vazio.</summary>
        public string TextOf(string name)
        {
            var e = _root?.Q(name);
            for (var a = e; a != null; a = a.parent)
                if (a.resolvedStyle.display == DisplayStyle.None || a.ClassListContains(HiddenClass)) return null;
            return e is TextElement t && !string.IsNullOrEmpty(t.text) ? t.text : null;
        }

        /// <summary>O texto da chave na língua atual, ou null enquanto a tabela não carregou.</summary>
        public string Text(string key, params object[] args) => _table?.GetEntry(key)?.GetLocalizedString(args);

        private void OnEnable()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _root = _document.rootVisualElement?.Q("topo-root");
            if (_root == null) return;
            _stage = _root.Q("topo-stage");
            _title = _root.Q<Label>("topo-title");
            _line = _root.Q<Label>("topo-line");
            _clock = _root.Q<Button>("topo-clock");
            _counter = _root.Q("topo-counter");
            _count = _root.Q<Label>("topo-count");
            _inPlace = _root.Q<Label>("topo-in-place");
            _clock.clicked += OnClock;
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged += OnTable;
            Refresh();
        }

        private void OnDisable()
        {
            if (_clock != null) _clock.clicked -= OnClock;
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged -= OnTable;
        }

        private void OnTable(StringTable table)
        {
            _table = table;
            Refresh();
        }

        private void OnClock() => ClockPressed?.Invoke();

        /// <inheritdoc />
        public void SetTitle(string glassId, string cut, int pieces, string title = null, string client = null)
        {
            if (glassId == _glassId && cut == _cut && pieces == _pieces && title == _orderTitle &&
                client == _client) return;
            _glassId = glassId;
            _cut = cut;
            _pieces = pieces;
            _orderTitle = title;
            _client = client;
            Refresh();
        }

        /// <inheritdoc />
        public void SetCounter(TableCounter counter, bool shown)
        {
            if (shown == _counterShown && counter.Placed == _counterValue.Placed && counter.Total == _counterValue.Total &&
                counter.Fixed == _counterValue.Fixed) return;
            _counterValue = counter;
            _counterShown = shown;
            RefreshCounter();
        }

        /// <inheritdoc />
        public void SetClock(int seconds, bool shown, bool hidden)
        {
            // HTML: T2 só redesenha quando o segundo muda ou no clique.
            if (seconds == _seconds && shown == _clockShown && hidden == _clockHidden) return;
            _seconds = seconds;
            _clockShown = shown;
            _clockHidden = hidden;
            RefreshClock();
        }

        private void Refresh()
        {
            if (_root == null) return;
            _root.EnableInClassList(HiddenClass, _glassId == null);
            if (_glassId != null)
            {
                _title.text = _orderTitle ?? Text("glass.name." + _glassId) ?? "";
                var pieces = Text(_pieces == 1 ? "bench.end.piece" : "bench.end.pieces", _pieces);
                _line.text = $"{_client ?? Text("bench.top.freeMode")} · {Text("bench.cut.name." + _cut)} · {pieces}";
            }
            RefreshCounter();
            RefreshClock();
        }

        private void RefreshCounter()
        {
            if (_counter == null) return;
            _counter.EnableInClassList("t06-contador--fora", !_counterShown);
            _count.text = Text("bench.top.counter", _counterValue.Placed, _counterValue.Total) ?? "";
            var inPlace = _counterValue.Fixed > 0 ? Text("bench.top.inPlace", _counterValue.Fixed) : null;
            // HTML: .t06-contador small, text-transform: uppercase (o USS não tem).
            var culture = LocalizationSettings.SelectedLocale?.Identifier.CultureInfo ?? CultureInfo.InvariantCulture;
            _inPlace.text = inPlace?.ToUpper(culture) ?? "";
            _inPlace.style.display = inPlace != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void RefreshClock()
        {
            if (_clock == null) return;
            _clock.EnableInClassList("t06-relogio--fora", !_clockShown);
            _clock.EnableInClassList("t06-relogio--oculto", _clockHidden);
            _clock.text = _clockHidden ? Text("bench.top.clockHidden") ?? "" : TableTimer.Format(Math.Max(0, _seconds));
            _clock.tooltip = Text(_clockHidden ? "bench.top.clockShow" : "bench.top.clockHide");
        }

        // A tela lógica de 1920 × 1080 cabe na janela (como os avisos e o painel do fim).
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
