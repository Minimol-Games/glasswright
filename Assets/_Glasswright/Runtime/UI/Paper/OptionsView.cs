using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E11 · as Opções: as abas à esquerda, as opções da aba no meio e a ajuda da que está em foco à direita. ↑ ↓ escolhem
    /// a opção, ← → mudam o valor, Q e E (LB e RB) trocam de aba e Esc (B) volta. HTML: a tela T10 da bancada (nl).
    /// </summary>
    public sealed class OptionsView : MonoBehaviour
    {
        private const string HiddenClass = "gw-op--oculto";
        private const string TabClass = "gw-op__aba";
        private const string TabOnClass = "gw-op__aba--on";
        private const string RowOnClass = "gw-op__linha--on";
        private const string CellOnClass = "gw-op__tecla--on";
        private const string ListeningClass = "gw-op__tecla--ouvindo";
        private const string ValueOnClass = "gw-op__valor--on";

        // HTML: .t10, repeating-linear-gradient(92deg, …): duas tábuas de 78 px com 2 px de junta, quase em pé.
        private const float Plank = 80;
        private const float Joint = 2;
        private const float Slant = 0.035f;
        private static readonly Color PlankA = new Color32(0x1D, 0x17, 0x12, 255);
        private static readonly Color PlankB = new Color32(0x24, 0x1C, 0x16, 255);
        private static readonly Color JointColor = new Color32(0x2B, 0x24, 0x1C, 255);

        [SerializeField] private UIDocument _document;

        private readonly List<VisualElement> _rows = new List<VisualElement>();
        private readonly List<List<Button>> _values = new List<List<Button>>();
        private readonly List<VisualElement> _cells = new List<VisualElement>();
        private readonly List<Label> _cellKeys = new List<Label>();
        private VisualElement _screen;
        private VisualElement _tabs;
        private ScrollView _list;
        private OptionsPage _page;
        private OptionsActions _actions;
        private bool _pad;
        private int _shownFrame = -1;

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        /// <summary>O que está na tela (testes).</summary>
        internal OptionsPage Page => _page;

        /// <summary>Quantos botões de valor a linha tem (testes).</summary>
        internal int ButtonCount(int row) => _values[row].Count;

        private void OnEnable()
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root == null) return;
            _screen = root.Q("op-tela");
            _tabs = root.Q("op-abas");
            _list = root.Q<ScrollView>("op-lista");
            _screen.Q("op-fundo").generateVisualContent += DrawPlanks;
            root.Q("op-seta").generateVisualContent += DrawArrow;
            root.Q<Button>("op-voltar").clicked += () => _actions?.Leave?.Invoke();
        }

        /// <summary>Abre a tela.</summary>
        public void Show(OptionsPage page, bool pad, OptionsActions actions)
        {
            if (_screen == null) OnEnable();
            _actions = actions;
            _pad = pad;
            _shownFrame = Time.frameCount;
            _screen.RemoveFromClassList(HiddenClass);
            Rebuild(page);
        }

        /// <summary>Outra aba ou outra língua: refaz a tela do começo.</summary>
        public void Rebuild(OptionsPage page)
        {
            _tabs.Clear();
            for (var i = 0; i < page.Tabs.Length; i++)
            {
                var n = i;
                var tab = new Button(() => _actions?.Tab?.Invoke(n)) { focusable = false };
                tab.AddToClassList(TabClass);
                Add(tab, "gw-op__aba-icone").AddToClassList("gw-op__aba-icone--" + i);
                AddLabel(tab, page.Tabs[i], "gw-op__aba-texto");
                _tabs.Add(tab);
            }
            Text("op-titulo", page.Title);
            Text("op-cab", page.Tabs[page.Tab]);
            _list.Clear();
            _rows.Clear();
            _values.Clear();
            _cells.Clear();
            _cellKeys.Clear();
            for (var i = 0; i < page.Rows.Length; i++)
            {
                AddRow(page.Rows[i], i);
                if (page.Shortcuts != null && page.Shortcuts.Row == i) AddShortcuts(page.Shortcuts);
            }
            _list.scrollOffset = Vector2.zero;
            Refresh(page);
        }

        /// <summary>O valor ou o foco mudou, com as mesmas linhas.</summary>
        public void Refresh(OptionsPage page, bool scroll = false)
        {
            _page = page;
            for (var i = 0; i < _tabs.childCount; i++) _tabs[i].EnableInClassList(TabOnClass, i == page.Tab);
            for (var i = 0; i < _rows.Count; i++)
            {
                _rows[i].EnableInClassList(RowOnClass, i == page.Focused && (page.Shortcuts?.Focused ?? -1) < 0);
                for (var v = 0; v < _values[i].Count; v++)
                    _values[i][v].EnableInClassList(ValueOnClass, v == page.Rows[i].Value);
            }
            RefreshShortcuts(page.Shortcuts);
            Text("op-ajuda-cab", page.HelpHeading?.ToUpper());
            Text("op-ajuda-nome", page.HelpName);
            Text("op-ajuda-texto", page.Help);
            Text("op-ajuda-falta", page.Missing);
            Text("op-ajuda-padrao", page.Defaults);
            ShowKeys();
            if (!scroll) return;
            // A primeira linha leva junto o cabeçalho dela.
            if (page.Focused == 0) _list.scrollOffset = Vector2.zero;
            else
            {
                var cell = page.Shortcuts?.Focused ?? -1;
                _list.ScrollTo(cell >= 0 ? _cells[cell] : _rows[page.Focused]);
            }
        }

        public void Close()
        {
            if (!Shown) return;
            _screen.AddToClassList(HiddenClass);
            _actions = null;
        }

        private void RefreshShortcuts(ShortcutList list)
        {
            if (list == null) return;
            for (var i = 0; i < _cells.Count; i++) _cells[i].EnableInClassList(CellOnClass, i == list.Focused);
            for (var i = 0; i < _cellKeys.Count; i++)
            {
                _cells[i].EnableInClassList(ListeningClass, i == list.Listening);
                _cellKeys[i].text = list.Cells[i].Key;
            }
        }

        // HTML: w, a grade de duas colunas, as fixas no fim dela e o botão embaixo.
        private void AddShortcuts(ShortcutList list)
        {
            var grid = Add(_list, "gw-op__teclado");
            for (var i = 0; i < list.Cells.Length; i++)
            {
                var n = i;
                var cell = new Button(() => _actions?.PressShortcut?.Invoke(n)) { focusable = false };
                cell.RegisterCallback<PointerEnterEvent>(_ => _actions?.FocusShortcut?.Invoke(n));
                _cellKeys.Add(AddCell(grid, cell, list.Cells[i]));
                _cells.Add(cell);
            }
            foreach (var c in list.Fixed)
            {
                var cell = new VisualElement { pickingMode = PickingMode.Ignore };
                cell.AddToClassList("gw-op__tecla--fixa");
                AddCell(grid, cell, c);
            }
            var count = list.Cells.Length;
            var restore = new Button(() => _actions?.PressShortcut?.Invoke(count)) { text = list.Restore, focusable = false };
            restore.AddToClassList("gw-op__restaurar");
            restore.RegisterCallback<PointerEnterEvent>(_ => _actions?.FocusShortcut?.Invoke(count));
            _list.Add(restore);
            _cells.Add(restore);
        }

        private static Label AddCell(VisualElement grid, VisualElement cell, ShortcutCell content)
        {
            cell.AddToClassList("gw-op__tecla");
            AddLabel(cell, content.Name, "gw-op__tecla-acao");
            AddLabel(cell, content.Key, "gw-op__tecla-nome");
            grid.Add(cell);
            return (Label)cell[1];
        }

        // HTML: R.capturaTecla, a primeira tecla apertada vai para a ação e para mais ninguém.
        private void Listen()
        {
            var k = Keyboard.current;
            if (k != null)
                foreach (var key in k.allKeys)
                    if (key != null && key.wasPressedThisFrame)
                    {
                        _actions?.Key?.Invoke(key.name);
                        return;
                    }
            var pad = Gamepad.current;
            if (pad != null && (pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame))
                _actions?.Key?.Invoke(null);
        }

        private void AddRow(OptionsRow row, int index)
        {
            if (row.Before != null) AddLabel(_list, row.Before, "gw-op__intro");
            if (row.Group != null) AddLabel(_list, row.Group.ToUpper(), "gw-op__grupo");
            if (row.Intro != null) AddLabel(_list, row.Intro, "gw-op__intro");
            var line = new VisualElement();
            line.AddToClassList("gw-op__linha");
            line.RegisterCallback<PointerEnterEvent>(_ => _actions?.Focus?.Invoke(index));
            var text = Add(line, "gw-op__linha-texto");
            AddLabel(text, row.Name, "gw-op__nome");
            AddLabel(text, row.Description, "gw-op__descricao");
            var values = Add(line, "gw-op__valores");
            values.EnableInClassList("gw-op__valores--vazio", row.Values.Length == 0);
            var buttons = new List<Button>();
            for (var v = 0; v < row.Values.Length; v++)
            {
                var n = v;
                var b = new Button(() => _actions?.Choose?.Invoke(index, n)) { text = row.Values[v], focusable = false };
                b.AddToClassList("gw-op__valor");
                b.EnableInClassList("gw-op__valor--falta", v == row.Dimmed);
                values.Add(b);
                buttons.Add(b);
            }
            _list.Add(line);
            _rows.Add(line);
            _values.Add(buttons);
        }

        private void Update()
        {
            // A tecla que abriu a tela não escolhe nada no mesmo quadro.
            if (!Shown || Time.frameCount == _shownFrame) return;
            if (_page?.Shortcuts != null && _page.Shortcuts.Listening >= 0)
            {
                Listen();
                return;
            }
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.anyKey.wasPressedThisFrame) SetPad(false);
                if (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) _actions?.Leave?.Invoke();
                else if (k.downArrowKey.wasPressedThisFrame) _actions?.Move?.Invoke(1);
                else if (k.upArrowKey.wasPressedThisFrame) _actions?.Move?.Invoke(-1);
                else if (k.rightArrowKey.wasPressedThisFrame) _actions?.Step?.Invoke(1);
                else if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame
                         || k.spaceKey.wasPressedThisFrame) _actions?.Press?.Invoke();
                else if (k.leftArrowKey.wasPressedThisFrame) _actions?.Step?.Invoke(-1);
                else if (k.eKey.wasPressedThisFrame) _actions?.MoveTab?.Invoke(1);
                else if (k.qKey.wasPressedThisFrame) _actions?.MoveTab?.Invoke(-1);
            }
            var pad = Gamepad.current;
            if (pad == null || !Shown) return;
            var right = pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame;
            var left = pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame;
            var down = pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame;
            var up = pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame;
            var leave = pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
            var press = pad.buttonSouth.wasPressedThisFrame;
            var next = pad.rightShoulder.wasPressedThisFrame;
            var previous = pad.leftShoulder.wasPressedThisFrame;
            if (right || left || down || up || leave || press || next || previous) SetPad(true);
            if (leave) _actions?.Leave?.Invoke();
            else if (down) _actions?.Move?.Invoke(1);
            else if (up) _actions?.Move?.Invoke(-1);
            else if (right) _actions?.Step?.Invoke(1);
            else if (press) _actions?.Press?.Invoke();
            else if (left) _actions?.Step?.Invoke(-1);
            else if (next) _actions?.MoveTab?.Invoke(1);
            else if (previous) _actions?.MoveTab?.Invoke(-1);
        }

        private void SetPad(bool pad)
        {
            if (_pad == pad) return;
            _pad = pad;
            ShowKeys();
        }

        private void ShowKeys() => Text("op-teclas", _pad ? _page.PadKeys : _page.Keys);

        private void Text(string name, string text)
        {
            var label = _screen.Q<Label>(name);
            label.text = text ?? "";
            label.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private static VisualElement Add(VisualElement parent, string className)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.AddToClassList(className);
            parent.Add(e);
            return e;
        }

        private static void AddLabel(VisualElement parent, string text, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("gw-op__texto");
            label.AddToClassList(className);
            parent.Add(label);
        }

        private static void DrawPlanks(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.contentRect.size;
            if (size.x <= 0 || size.y <= 0) return;
            var p = ctx.painter2D;
            var lean = size.y * Slant;
            var i = 0;
            for (var x = 0f; x < size.x + lean; x += Plank, i++)
            {
                Fill(p, i % 2 == 0 ? PlankA : PlankB, x, Plank - Joint, lean, size.y);
                Fill(p, i % 2 == 0 ? JointColor : PlankA, x + Plank - Joint, Joint, lean, size.y);
            }
        }

        private static void Fill(Painter2D p, Color color, float x, float width, float lean, float height)
        {
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(new Vector2(x, 0));
            p.LineTo(new Vector2(x + width, 0));
            p.LineTo(new Vector2(x + width - lean, height));
            p.LineTo(new Vector2(x - lean, height));
            p.ClosePath();
            p.Fill();
        }

        private static void DrawArrow(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.contentRect.size;
            var p = ctx.painter2D;
            var c = size / 2;
            var r = size.x * 0.25f;
            p.strokeColor = new Color32(0x2B, 0x1C, 0x11, 255);
            p.lineWidth = 2.4f;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(c.x + r, c.y));
            p.LineTo(new Vector2(c.x - r, c.y));
            p.MoveTo(new Vector2(c.x, c.y - r));
            p.LineTo(new Vector2(c.x - r, c.y));
            p.LineTo(new Vector2(c.x, c.y + r));
            p.Stroke();
        }
    }
}
