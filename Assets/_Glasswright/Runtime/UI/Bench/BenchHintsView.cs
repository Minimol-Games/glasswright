using System.Collections.Generic;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Options;
using Glasswright.Framework.Bench;
using Glasswright.Framework.Input;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D04 · a barra de dicas da montagem (HTML: gwDicasRender e o .gw-dicas): cada item com as teclas (.gw-kbd) ou os
    /// botões do gamepad (.gp-glifo) e o texto. Os textos vêm da tabela UI (bench.hints.*). A bancada manda os mesmos
    /// itens a cada quadro; a barra só é refeita quando eles mudam.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchHintsView : MonoBehaviour, IBenchHints, IKeyLabels
    {
        private const string HiddenClass = "gw-dicas-escondido";

        [SerializeField] private UIDocument _document;

        [Tooltip("A tabela dos textos (UI): bench.hints.*.")]
        [SerializeField] private LocalizedStringTable _texts;

        private VisualElement _root, _stage, _bar;
        private StringTable _table;
        private IReadOnlyList<TableHintItem> _items;
        private bool _gamepad;
        private PadFamily _family;

        /// <summary>A barra está à vista (para os testes).</summary>
        public bool Shown => _items != null && _root != null && !_root.ClassListContains(HiddenClass);

        /// <summary>Os textos dos itens, da esquerda (para os testes).</summary>
        public string[] ItemTexts => _bar?.Query<Label>(className: "gw-dicas__texto").ToList()
            .ConvertAll(l => l.text).ToArray();

        /// <summary>As teclas e botões, da esquerda (para os testes).</summary>
        public string[] KeyTexts => _bar?.Query<Label>(className: "gw-dicas__tecla").ToList()
            .ConvertAll(l => l.text).ToArray();

        /// <summary>Os botões estão desenhados como os do gamepad (para os testes).</summary>
        public bool ShowsGamepad => _bar?.Q(className: "gw-dicas__glifo") != null;

        /// <summary>O texto da chave na língua atual, ou null enquanto a tabela não carregou.</summary>
        public string Text(string key) => _table?.GetEntry(key)?.GetLocalizedString();

        private void OnEnable()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _root = _document.rootVisualElement?.Q("dicas-root");
            if (_root == null) return;
            _stage = _root.Q("dicas-stage");
            _bar = _root.Q("dicas-bar");
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged += OnTable;
            Refresh();
        }

        private void OnDisable()
        {
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged -= OnTable;
        }

        private void OnTable(StringTable table)
        {
            _table = table;
            Refresh();
        }

        /// <inheritdoc />
        public void Show(IReadOnlyList<TableHintItem> items, bool gamepad)
        {
            var family = PadButtons.Family;
            if (ReferenceEquals(items, _items) && gamepad == _gamepad && family == _family) return;
            _family = family;
            _items = items;
            _gamepad = gamepad;
            Refresh();
        }

        private ShortcutLabels _keys;

        /// <inheritdoc />
        public void SetKeyLabels(ShortcutLabels labels)
        {
            _keys = labels;
            Refresh();
        }

        private void Refresh()
        {
            if (_root == null) return;
            _root.EnableInClassList(HiddenClass, _items == null);
            _bar.EnableInClassList("gw-dicas--ps", _family == PadFamily.PlayStation);
            _bar.EnableInClassList("gw-dicas--nin", _family == PadFamily.Nintendo);
            _bar.Clear();
            if (_items == null) return;
            for (var i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                var it = new VisualElement { pickingMode = PickingMode.Ignore };
                it.AddToClassList("gw-dicas__it");
                it.EnableInClassList("gw-dicas__it--primeiro", i == 0);
                it.EnableInClassList("gw-dicas__it--sem-tecla", item.Keys.Length == 0);
                for (var k = 0; k < item.Keys.Length; k++)
                {
                    var name = _gamepad ? PadButtonNames.Of(_family, item.Keys[k])
                        : _keys != null ? _keys.Relabel(item.Keys[k]) : item.Keys[k];
                    var key = MakeLabel(name, "gw-dicas__tecla");
                    key.AddToClassList(_gamepad ? "gw-dicas__glifo" : "gw-dicas__kbd");
                    key.EnableInClassList("gw-dicas__glifo--primeiro", _gamepad && k == 0);
                    // HTML: G8, a cor é a do botão; os de mais de uma letra são pílulas.
                    if (_gamepad)
                        key.AddToClassList("gw-dicas__glifo--" + (item.Keys[k].Length > 1 ? "pilula" : item.Keys[k].ToLowerInvariant()));
                    it.Add(key);
                }
                it.Add(MakeLabel(Text(item.TextKey) ?? "", "gw-dicas__texto"));
                _bar.Add(it);
            }
        }

        private static Label MakeLabel(string text, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }

        // A tela lógica de 1920 × 1080 cabe na janela (como as outras barras da mesa).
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
