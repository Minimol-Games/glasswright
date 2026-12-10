using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Bench.Tools;
using Glasswright.Framework.Bench;
using Glasswright.Framework.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D08 · a barra de ferramentas da mesa (HTML: R1, .t06-ferr): um botão por ferramenta com ícone e rótulo, a dica
    /// com a tecla ao lado (.t06-dica), os botões trancados da loja (gw103_barraExtra), o "? Estojo" e a tabela do
    /// estojo (gw103_estojo), e a faixa "Ver só… / Ver todas" do filtro (.t06-verso). Os textos vêm da tabela UI
    /// (chaves bench.tools.*); as teclas, das ações do input.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchToolbarView : MonoBehaviour, IBenchToolbar
    {
        private const string Hidden = "gw-escondido";
        private const string ButtonClass = "t06-ferr__botao";
        private const string PressedClass = "t06-ferr__botao--apertado";
        private const string PadHoverClass = "t06-ferr__botao--gp";
        private const string LockedClass = "gw103-tranc";
        private const float TipRight = 12, TipDown = 18; // HTML: X1, à direita + 12 e abaixo + 18 do botão

        [SerializeField] private UIDocument _document;

        [Tooltip("A tabela UI, com as chaves bench.tools.*.")]
        [SerializeField] private LocalizedStringTable _texts;

        [Tooltip("O cursor do gamepad (implementa IVirtualCursor): o A sobre um botão o aperta.")]
        [SerializeField] private MonoBehaviour _virtualCursor;

        [Header("Teclas mostradas na dica (as ações da mesa)")]
        [SerializeField] private InputActionReference _borderKey;
        [SerializeField] private InputActionReference _leadKey;
        [SerializeField] private InputActionReference _spreadKey;
        [SerializeField] private InputActionReference _gatherKey;

        private readonly Dictionary<BenchTool, Button> _buttons = new Dictionary<BenchTool, Button>();
        private readonly List<(Button Button, ToolbarButton Data)> _all = new List<(Button, ToolbarButton)>();
        private IReadOnlyList<ToolbarButton> _shown;
        private IReadOnlyList<KitRow> _kit;
        private StringTable _table;
        private IVirtualCursor _cursor;
        private VisualElement _root, _stage, _bar, _filter, _tip, _kitPanel;
        private ScrollView _kitRows;
        private Label _filterText, _tipText, _tipKey;
        private Button _filterAll, _kitClose, _kitButton;
        private TableFilter _filterShown;
        private bool _padWasPressed;
        private VisualElement _padHover;

        /// <inheritdoc />
        public event Action<BenchTool> ToolClicked;

        /// <inheritdoc />
        public event Action ShowAll;

        /// <inheritdoc />
        public bool KitOpen => _kitPanel != null && !_kitPanel.ClassListContains(Hidden);

        /// <summary>A barra está à vista.</summary>
        public bool Shown => _bar != null && !_bar.ClassListContains(Hidden);

        private void Awake()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _cursor = _virtualCursor as IVirtualCursor;
        }

        private void OnEnable()
        {
            _root = _document.rootVisualElement;
            _stage = _root.Q("tools-stage");
            _bar = _root.Q("tools-bar");
            _filter = _root.Q("tools-filter");
            _filterText = _root.Q<Label>("tools-filter-text");
            _filterAll = _root.Q<Button>("tools-filter-all");
            _tip = _root.Q("tools-tip");
            _tipText = _root.Q<Label>("tools-tip-text");
            _tipKey = _root.Q<Label>("tools-tip-key");
            _kitPanel = _root.Q("tools-kit");
            _kitRows = _root.Q<ScrollView>("tools-kit-rows");
            _kitClose = _root.Q<Button>("tools-kit-close");
            _filterAll.clicked += OnShowAll;
            _kitClose.clicked += CloseKit;
            // HTML: o clique no véu (fora da caixa) fecha.
            _kitPanel.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.target == _kitPanel) CloseKit();
            });
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            _texts.TableChanged += OnTable;
        }

        private void OnDisable()
        {
            if (_filterAll != null) _filterAll.clicked -= OnShowAll;
            if (_kitClose != null) _kitClose.clicked -= CloseKit;
            _texts.TableChanged -= OnTable;
        }

        private void OnTable(StringTable table)
        {
            _table = table;
            Rebuild();
        }

        /// <inheritdoc />
        public void Show(IReadOnlyList<ToolbarButton> buttons, IReadOnlyList<KitRow> kit)
        {
            if (buttons != null && _shown != null && buttons.SequenceEqual(_shown) && kit != null && _kit != null &&
                kit.SequenceEqual(_kit))
                return;
            _shown = buttons;
            _kit = kit;
            Rebuild();
        }

        /// <inheritdoc />
        public void SetState(IReadOnlyCollection<BenchTool> pressed, TableFilter filter)
        {
            foreach (var kv in _buttons) kv.Value.EnableInClassList(PressedClass, pressed.Contains(kv.Key));
            if (filter == _filterShown || _filter == null) return;
            _filterShown = filter;
            RefreshFilter();
        }

        /// <inheritdoc />
        public bool IsOver(Vector2 screenPixel)
        {
            if (_root?.panel == null || !Shown) return false;
            var picked = _root.panel.Pick(ToPanel(screenPixel));
            return picked != null && picked != _root && picked != _stage;
        }

        private void Update()
        {
            if (_root?.panel == null) return;
            if (KitOpen && (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                            Gamepad.current?.buttonEast.wasPressedThisFrame == true))
                CloseKit();

            // HTML: o cursor do gamepad passa por cima (gp-hover) e o A aperta o botão sob ele.
            var visible = _cursor != null && _cursor.Visible;
            var under = visible ? ButtonAt(_cursor.ScreenPixel) : null;
            if (under != _padHover)
            {
                _padHover?.RemoveFromClassList(PadHoverClass);
                _padHover?.RemoveFromClassList("gw103-estojo__fechar--gp");
                _padHover = under;
                _padHover?.AddToClassList(KitOpen ? "gw103-estojo__fechar--gp" : PadHoverClass);
                if (under != null && !KitOpen) ShowTip(under);
                else if (!KitOpen && visible) HideTip();
            }

            var pressed = visible && _cursor.Pressed;
            if (pressed && !_padWasPressed && under != null)
                using (var e = NavigationSubmitEvent.GetPooled())
                {
                    e.target = under;
                    under.SendEvent(e);
                }
            _padWasPressed = pressed;
        }

        // O botão da barra (ou o Fechar do estojo aberto) sob o pixel da janela.
        private VisualElement ButtonAt(Vector2 pixel)
        {
            var picked = _root.panel.Pick(ToPanel(pixel));
            for (var e = picked; e != null && e != _root; e = e.parent)
                if (KitOpen ? e == _kitClose : e.ClassListContains(ButtonClass))
                    return e;
            return null;
        }

        private void Rebuild()
        {
            if (_bar == null || _table == null) return;
            _bar.Clear();
            _buttons.Clear();
            _all.Clear();
            _padHover = null;
            HideTip();
            var show = _shown != null;
            _bar.EnableInClassList(Hidden, !show);
            if (!show)
            {
                CloseKit();
                _filter.AddToClassList(Hidden);
                return;
            }

            foreach (var data in _shown)
            {
                var b = ToolButton(data.Tool, Text($"bench.tools.{Key(data.Tool)}"));
                if (data.Locked)
                {
                    b.AddToClassList(LockedClass);
                    b.clicked += () => ShowTip(b);
                }
                else
                {
                    var tool = data.Tool;
                    b.clicked += () => ToolClicked?.Invoke(tool);
                    _buttons[tool] = b;
                }
                _all.Add((b, data));
                _bar.Add(b);
            }

            // HTML: gw103_botaoAjuda, o "?" sempre por último.
            _kitButton = new Button { name = "tools-kit-button" };
            _kitButton.AddToClassList(ButtonClass);
            _kitButton.AddToClassList("gw103-ajuda");
            var mark = new Label("?") { pickingMode = PickingMode.Ignore };
            mark.AddToClassList("gw103-ajuda__marca");
            _kitButton.Add(mark);
            _kitButton.Add(LabelOf(Text("bench.tools.kit"), "t06-ferr__rotulo"));
            _kitButton.clicked += OpenKit;
            Hover(_kitButton);
            _bar.Add(_kitButton);

            _kitPanel.Q<Label>("tools-kit-title").text = Text("bench.tools.kit.title");
            _kitPanel.Q<Label>("tools-kit-sub").text = Text("bench.tools.kit.sub");
            _kitClose.text = Text("bench.tools.kit.close");
            FillKit();
            _filterShown = (TableFilter)(-1);
        }

        private Button ToolButton(BenchTool tool, string label)
        {
            var b = new Button { name = $"tools-{Key(tool)}" };
            b.AddToClassList(ButtonClass);
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("t06-ferr__icone");
            icon.AddToClassList($"t06-ferr__icone--{tool}");
            b.Add(icon);
            b.Add(LabelOf(label, "t06-ferr__rotulo"));
            Hover(b);
            return b;
        }

        private void Hover(Button b)
        {
            b.RegisterCallback<PointerEnterEvent>(_ => ShowTip(b));
            b.RegisterCallback<PointerLeaveEvent>(_ => HideTip());
            b.RegisterCallback<FocusInEvent>(_ => ShowTip(b));
            b.RegisterCallback<FocusOutEvent>(_ => HideTip());
        }

        // HTML: X1, a dica à direita do botão, com a tecla; nas trancadas, a loja.
        private void ShowTip(VisualElement b)
        {
            if (b == null) return;
            string text, key = null;
            if (b == _kitButton) text = Text("bench.tools.kit.tip");
            else
            {
                var data = _all.FirstOrDefault(x => x.Button == b).Data;
                if (data.Locked)
                {
                    var name = Text($"bench.tools.store.{StoreId(data.Tool)}");
                    text = data.Status == ToolStoreStatus.Arriving
                        ? Text("bench.tools.locked.arriving", name)
                        : Text("bench.tools.locked.price", name, data.Price);
                }
                else
                {
                    text = Text($"bench.tools.{Key(data.Tool)}.tip");
                    key = KeyOf(data.Tool);
                }
            }

            _tipText.text = text;
            _tipKey.text = key ?? "";
            _tipKey.EnableInClassList(Hidden, string.IsNullOrEmpty(key));
            var r = b.ChangeCoordinatesTo(_stage, new Rect(Vector2.zero, b.layout.size));
            _tip.style.left = r.xMax + TipRight;
            _tip.style.top = r.yMin + TipDown;
            _tip.RemoveFromClassList(Hidden);
        }

        private void HideTip() => _tip?.AddToClassList(Hidden);

        private void RefreshFilter()
        {
            var on = _filterShown == TableFilter.Border || _filterShown == TableFilter.Corners ||
                     _filterShown == TableFilter.Lead;
            _filter.EnableInClassList(Hidden, !on || !Shown);
            if (!on || _table == null) return;
            _filterText.text = Text(_filterShown switch
            {
                TableFilter.Border => "bench.tools.only.border",
                TableFilter.Corners => "bench.tools.only.corners",
                _ => "bench.tools.only.lead",
            });
            _filterAll.text = Text("bench.tools.only.all");
        }

        private void OnShowAll() => ShowAll?.Invoke();

        private void OpenKit()
        {
            if (_kitPanel == null) return;
            if (KitOpen)
            {
                CloseKit();
                return;
            }
            HideTip();
            _kitPanel.RemoveFromClassList(Hidden);
            _kitClose.Focus();
        }

        private void CloseKit() => _kitPanel?.AddToClassList(Hidden);

        // HTML: gw103_estojo, uma linha por ficha: nome e tecla, o que faz, de onde vem.
        private void FillKit()
        {
            _kitRows.Clear();
            if (_kit == null) return;
            foreach (var row in _kit)
            {
                var line = new VisualElement { name = $"tools-kit-{row.Id}" };
                line.AddToClassList("gw103-estojo__linha");
                if (row.InStore) line.AddToClassList("gw103-estojo__linha--loja");

                var name = new VisualElement();
                name.AddToClassList("gw103-estojo__nome");
                name.Add(LabelOf(Text($"bench.tools.kit.{row.Id}.name"), "gw103-estojo__nome-texto"));
                var keyText = Text($"bench.tools.kit.{row.Id}.key");
                if (keyText != "—") name.Add(LabelOf(keyText, "gw103-estojo__kbd"));
                line.Add(name);

                var does = Text($"bench.tools.kit.{row.Id}.does");
                if (row.Id == "F01") does += " " + Text("bench.tools.kit.corners");
                var faz = new VisualElement();
                faz.AddToClassList("gw103-estojo__faz");
                faz.Add(LabelOf(does, null));
                line.Add(faz);

                var from = new VisualElement();
                from.AddToClassList("gw103-estojo__de");
                from.Add(LabelOf(row.FromKit ? Text("bench.tools.kit.from.ada")
                    : row.Status == ToolStoreStatus.Owned ? Text("bench.tools.kit.from.yours")
                    : row.Status == ToolStoreStatus.Arriving ? Text("bench.tools.kit.from.tomorrow")
                    : Text("bench.tools.kit.from.price", row.Price), null));
                line.Add(from);
                _kitRows.Add(line);
            }
        }

        /// <summary>Para os testes: o texto da dica à vista, ou null.</summary>
        public string TipText => _tip == null || _tip.ClassListContains(Hidden) ? null : _tipText.text;

        /// <summary>Para os testes: o texto da faixa do filtro à vista, ou null.</summary>
        public string FilterText => _filter == null || _filter.ClassListContains(Hidden) ? null : _filterText.text;

        /// <summary>Para os testes: o elemento pelo nome.</summary>
        public VisualElement Element(string name) => _root?.Q(name);

        private static Label LabelOf(string text, string cls)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            if (cls != null) l.AddToClassList(cls);
            return l;
        }

        private string Text(string key, params object[] args)
        {
            var entry = _table?.GetEntry(key);
            if (entry == null) return key;
            return args.Length == 0 ? entry.GetLocalizedString() : entry.GetLocalizedString(args);
        }

        private string KeyOf(BenchTool tool)
        {
            var a = tool switch
            {
                BenchTool.Border => _borderKey,
                BenchTool.Lead => _leadKey,
                BenchTool.Spread => _spreadKey,
                BenchTool.Gather => _gatherKey,
                _ => null,
            };
            return a != null && a.action != null ? a.action.GetBindingDisplayString() : null;
        }

        private static string Key(BenchTool tool) => tool switch
        {
            BenchTool.Border => "border",
            BenchTool.Reference => "reference",
            BenchTool.Spread => "spread",
            BenchTool.Gather => "gather",
            BenchTool.Lead => "lead",
            BenchTool.Piles => "piles",
            BenchTool.Locator => "locator",
            BenchTool.Magnifier => "magnifier",
            _ => "cloth",
        };

        private static string StoreId(BenchTool tool) =>
            tool == BenchTool.Locator ? BenchToolbar.LocatorId : BenchToolbar.MagnifierId;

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

        private Vector2 ToPanel(Vector2 pixel) =>
            RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(pixel.x, Screen.height - pixel.y));

        private void OnValidate()
        {
            if (_virtualCursor != null && !(_virtualCursor is IVirtualCursor)) _virtualCursor = null;
        }
    }
}
