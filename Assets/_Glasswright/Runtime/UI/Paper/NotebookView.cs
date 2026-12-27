using System;
using System.Collections.Generic;
using Glasswright.Core.Options;
using Glasswright.Framework.Input;
using Glasswright.Framework.Legibility;
using Glasswright.UI.Hud;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E07 · o caderno da oficina, aberto em duas folhas sobre a mesa escura: a página Hoje, com o passo de agora, o
    /// vidro que falta, o que vem depois, o que está a caminho, as encomendas abertas e o saldo da lata; Encomendas, com
    /// a lista e a folha de cada uma; Cartas lidas, com as cartas guardadas; e Ofício, com o livro-caixa, o nome na
    /// cidade e as janelas feitas. Em Hoje o foco começa no botão do passo e ↑↓ trocam em roda; em Encomendas ↑↓ trocam a
    /// escolhida e em Cartas lidas ↑↓ e ←→ trocam a carta. Q/E, Tab, 1 a 4 (LB/RB) trocam de aba, Enter, Espaço e A
    /// escolhem, G (X) vai à Glass Co., Esc e B fecham. HTML: GWL8, SCR.cad (pgHoje, pgEnc, pgCar, pgOfi).
    /// </summary>
    public sealed class NotebookView : MonoBehaviour
    {
        private const string HiddenClass = "gw-cad--oculto";
        private const string ButtonFocusClass = "gw-cad__botao--foco";
        private const string RowFocusClass = "gw-cad__linha--foco";
        private const string RowOnClass = "gw-cad__linha--on";
        private const string TabOnClass = "gw-cad__aba--on";
        private const string HeldClass = "gw-cad__botao-vazado--parado";
        private const int TabCount = 4;
        private const string ArrowKeys = "\u2191\u2193";
        private const string LeftKey = "\u2190";
        private const string RightKey = "\u2192";

        // HTML: S.H > 950 ? 9 : 7, e a letra da carta de 23 a 14 px até caber na folha.
        private const float TallStage = 950f;
        private const int LettersOnTallStage = 9;
        private const int LettersOnStage = 7;
        private const int EntriesOnTallStage = 10;
        private const int EntriesOnStage = 8;
        private const int LessonsOnTallStage = 5;
        private const int LessonsOnStage = 4;
        private const int LargestLetter = 23;
        private const int SmallestLetter = 14;
        private const float ParagraphGap = 0.4f;
        private const float CraftStep = 120f;
        private const int NowIndex = -1;

        // HTML: radial-gradient(1200px 700px at 40% 45%, #4a321f, #2b1c11 55%, #170f09).
        private static readonly Color DeskLight = new Color32(74, 50, 31, 255);
        private static readonly Color DeskMiddle = new Color32(43, 28, 17, 255);
        private static readonly Color DeskDark = new Color32(23, 15, 9, 255);

        // HTML: inset 22px 0 26px -18px rgba(60,40,20,.5), a sombra da lombada.
        private static readonly Color Gutter = new Color(60 / 255f, 40 / 255f, 20 / 255f, 0.42f);
        private static readonly Color Ink = new Color32(58, 42, 28, 255);
        private static readonly Color Green = new Color32(63, 90, 69, 255);
        private static readonly Color Eyelet = new Color32(43, 28, 17, 255);
        private static readonly Color EyeletRing = new Color32(184, 138, 58, 255);
        private const float GutterWidth = 26f;

        // HTML: janela(q, 150, 190), com 4 px de folga e a cruz a 52% da altura.
        private static readonly Color WindowFill = new Color32(239, 230, 207, 255);
        private static readonly Color WindowEdge = new Color32(42, 28, 14, 255);
        private static readonly Color WindowCross = new Color32(140, 115, 80, 255);
        private const float WindowMargin = 8f;
        private const float WindowCrossHeight = 0.52f;
        private const float DashLength = 5f;
        private const float PictureWidth = 150f;
        private const float PictureHeight = 190f;
        private const int DeskSegments = 48;

        // HTML: mini(q, 82, 100) e a borda tracejada de .thumb i; .ros.on, radial-gradient(circle at 35% 30%).
        private const float ThumbWidth = 82f;
        private const float ThumbHeight = 100f;
        private static readonly Color ThumbEdge = new Color32(185, 162, 116, 255);
        private static readonly Color RosetteLight = new Color32(255, 233, 176, 255);
        private static readonly Color RosetteGold = new Color32(184, 138, 58, 255);
        private const int RosetteSegments = 24;

        [SerializeField] private UIDocument _document;

        [Tooltip("O glifo das teclas A e B no teclado e no gamepad (HTML: KEY).")]
        [SerializeField] private HudKeyGlyph[] _glyphs = new HudKeyGlyph[0];

        private VisualElement _screen;
        private Button _button;
        private VisualElement _hint;
        private readonly List<VisualElement> _later = new List<VisualElement>();
        private readonly List<int> _focusable = new List<int>();
        private readonly VisualElement[] _tabs = new VisualElement[TabCount];
        private readonly VisualElement[] _leftPages = new VisualElement[TabCount];
        private readonly VisualElement[] _rightPages = new VisualElement[TabCount];
        private VisualElement _window;
        private NotebookToday _today;
        private NotebookOrders _orders;
        private NotebookLetters _letters;
        private NotebookCraft _craft;
        private bool _craftOnTallStage;
        private VisualElement _stage;
        private ScrollView _letterBody;
        private ScrollView _left;
        private ScrollView _right;
        private VisualElement _newMark;
        private NotebookActions _actions;
        private int _focus;
        private bool _pad;
        private PadFamily _padFamily;
        private int _shownFrame = -1;

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        /// <summary>O caderno fechou (antes da escolha correr).</summary>
        public event Action Closed;

        internal NotebookToday Today => _today;

        /// <summary>A aba Encomendas aberta por último, ou null.</summary>
        internal NotebookOrders Orders => _orders;

        /// <summary>A aba Cartas lidas aberta por último, ou null.</summary>
        internal NotebookLetters Letters => _letters;

        /// <summary>A aba Ofício aberta por último, ou null.</summary>
        internal NotebookCraft Craft => _craft;

        /// <summary>O ponto vermelho na aba Cartas lidas (testes).</summary>
        internal bool NewMarkShown => _newMark.style.display != DisplayStyle.None;

        internal NotebookTab Tab { get; private set; }

        /// <summary>O texto de um rótulo pelo nome no UXML, ou null escondido (testes).</summary>
        internal string TextOf(string name)
        {
            var label = _screen.Q<Label>(name);
            return label.style.display == DisplayStyle.None ? null : label.text;
        }

        /// <summary>O papel que rola, pelo nome.</summary>
        internal ScrollView PageOf(string name) => _screen.Q<ScrollView>(name);

        /// <summary>O que está em foco: −1 é o passo de agora, depois as linhas de "Depois" e as encomendas abertas (testes).</summary>
        internal int? Focused => _focusable.Count > 0 ? _focusable[_focus] : (int?)null;

        internal string HintText { get; private set; }

        private void OnEnable()
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root == null) return;
            _screen = root.Q("cad-tela");
            _hint = root.Q("cad-dica");
            _button = root.Q<Button>("cad-ir");
            _button.clicked += ChooseStep;
            root.Q<Button>("cad-fechar").clicked += Close;
            root.Q<Button>("cad-enc-ir").clicked += ChooseOrderStep;
            root.Q<Button>("cad-enc-loja").clicked += ChooseShop;
            _window = root.Q("cad-enc-janela");
            _window.generateVisualContent += DrawWindow;
            root.Q<Button>("cad-car-enc").clicked += ChooseLetterOrder;
            root.Q<Button>("cad-car-nova").clicked += () => MoveLetter(-1);
            root.Q<Button>("cad-car-antiga").clicked += () => MoveLetter(1);
            _newMark = root.Q("cad-aba-car-ponto");
            _letterBody = root.Q<ScrollView>("cad-car-corpo");
            _letterBody.RegisterCallback<GeometryChangedEvent>(_ => FitLetter());
            _stage = root.Q(className: "gw-cad__palco");
            _stage.RegisterCallback<GeometryChangedEvent>(_ => Refit());
            for (var i = 0; i < TabCount; i++)
            {
                var tab = (NotebookTab)i;
                _tabs[i] = root.Q("cad-aba-" + i);
                _tabs[i].RegisterCallback<ClickEvent>(_ => OpenTab(tab));
                _leftPages[i] = root.Q("cad-esq-" + i);
                _rightPages[i] = root.Q("cad-dir-" + i);
            }
            _screen.generateVisualContent += DrawDesk;
            _left = root.Q<ScrollView>("cad-esq");
            _right = root.Q<ScrollView>("cad-dir");
            _left.generateVisualContent += ctx => DrawGutter(ctx, true);
            _right.generateVisualContent += ctx => DrawGutter(ctx, false);
        }

        /// <summary>Abre o caderno na página Hoje. O caderno fecha antes de qualquer escolha.</summary>
        public void Show(NotebookToday today, bool pad, NotebookActions actions)
        {
            if (_screen == null) OnEnable();
            _today = today;
            _orders = null;
            _letters = null;
            _craft = null;
            _actions = actions;
            _pad = pad;
            _shownFrame = Time.frameCount;
            Fill();
            _focusable.Clear();
            if (today.Button != null) _focusable.Add(NowIndex);
            for (var i = 0; i < today.Later.Count + today.Orders.Count; i++) _focusable.Add(i);
            _screen.RemoveFromClassList(HiddenClass);
            TurnTo(NotebookTab.Today);
        }

        /// <summary>Troca de aba; a encomenda escolhida antes continua escolhida (HTML: tab).</summary>
        internal void OpenTab(NotebookTab tab)
        {
            if (!Shown || tab == Tab) return;
            if (tab == NotebookTab.Orders) SelectOrder(_orders?.Selected);
            else if (tab == NotebookTab.Letters) SelectLetter(_letters?.Selected ?? 0);
            else if (tab == NotebookTab.Craft) ShowCraft();
            else TurnTo(tab);
        }

        /// <summary>Abre a aba Encomendas com a encomenda escolhida (HTML: act enc e se).</summary>
        internal void SelectOrder(string orderId)
        {
            if (!Shown || _actions?.Orders == null) return;
            _orders = _actions.Orders(orderId);
            FillOrders();
            TurnTo(NotebookTab.Orders);
        }

        /// <summary>Abre a aba Cartas lidas na carta da posição pedida (HTML: act sc e cnav).</summary>
        internal void SelectLetter(int index)
        {
            if (!Shown || _actions?.Letters == null) return;
            _letters = _actions.Letters(index, VisibleLetters);
            FillLetters();
            TurnTo(NotebookTab.Letters);
        }

        // HTML: act tab, pgOfi.
        private void ShowCraft()
        {
            if (_actions?.Craft == null) return;
            _craftOnTallStage = OnTallStage;
            _craft = _actions.Craft(OnTallStage ? EntriesOnTallStage : EntriesOnStage, OnTallStage ? LessonsOnTallStage : LessonsOnStage);
            FillCraft();
            TurnTo(NotebookTab.Craft);
        }

        private bool OnTallStage => _stage.layout.height > TallStage;

        private int VisibleLetters => OnTallStage ? LettersOnTallStage : LettersOnStage;

        // Sem dar a volta (HTML: ArrowDown e ArrowRight, ArrowUp e ArrowLeft).
        private void MoveLetter(int direction)
        {
            if (_letters == null || _letters.Total == 0) return;
            var next = Mathf.Clamp(_letters.Selected + direction, 0, _letters.Total - 1);
            if (next != _letters.Selected) SelectLetter(next);
        }

        // HTML: refit.
        private void Refit()
        {
            if (Shown && Tab == NotebookTab.Craft && _craftOnTallStage != OnTallStage) ShowCraft();
            else if (Shown && Tab == NotebookTab.Letters && _letters.Rows.Count != Mathf.Min(_letters.Total, VisibleLetters))
                SelectLetter(_letters.Selected);
        }

        /// <summary>"Ver a encomenda": a aba Encomendas na encomenda da carta (HTML: act toenc).</summary>
        internal void ChooseLetterOrder()
        {
            if (Tab == NotebookTab.Letters && _letters?.Sheet?.OrderId != null) SelectOrder(_letters.Sheet.OrderId);
        }

        private void TurnTo(NotebookTab tab)
        {
            if (tab != Tab) PaperScroll.ToTop(_left);
            PaperScroll.ToTop(_right);
            Tab = tab;
            _focus = 0;
            for (var i = 0; i < TabCount; i++)
            {
                var on = i == (int)tab;
                _tabs[i].EnableInClassList(TabOnClass, on);
                _leftPages[i].style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                _rightPages[i].style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            }
            var anyNew = _letters?.AnyNew ?? _today.AnyNewLetter;
            _newMark.style.display = anyNew && tab != NotebookTab.Letters ? DisplayStyle.Flex : DisplayStyle.None;
            ShowFocus();
        }

        private void NextTab(int direction) => OpenTab((NotebookTab)(((int)Tab + direction + TabCount) % TabCount));

        /// <summary>Fecha sem escolher (HTML: sair).</summary>
        public void Close()
        {
            if (!Shown) return;
            _screen.AddToClassList(HiddenClass);
            _actions = null;
            Closed?.Invoke();
        }

        /// <summary>Aperta o botão do passo de agora.</summary>
        internal void ChooseStep()
        {
            var then = _actions;
            if (!Shown || _today.Button == null) return;
            Close();
            then?.Step?.Invoke();
        }

        /// <summary>Aperta o botão do passo na folha da encomenda escolhida.</summary>
        internal void ChooseOrderStep()
        {
            var then = _actions;
            if (!Shown || _orders?.Sheet?.Button == null) return;
            Close();
            then?.OrderStep?.Invoke(_orders.Selected);
        }

        /// <summary>Aperta "Ir à Glass Co." no pé da lista de vidro.</summary>
        internal void ChooseShop()
        {
            var then = _actions;
            if (!Shown || _orders?.Sheet?.ShopButton == null) return;
            Close();
            then?.Shop?.Invoke();
        }

        /// <summary>Escolhe a linha <paramref name="i"/> de "Depois".</summary>
        internal void ChooseLater(int i)
        {
            var then = _actions;
            if (!Shown || i < 0 || i >= _today.Later.Count) return;
            Close();
            then?.Later?.Invoke(i);
        }

        /// <summary>
        /// Em Hoje passa o foco adiante ou para trás, em roda; em Encomendas e em Cartas lidas troca a escolhida, sem dar
        /// a volta (HTML: ArrowDown, ArrowUp).
        /// </summary>
        internal void MoveFocus(int direction)
        {
            if (!Shown) return;
            if (Tab == NotebookTab.Orders)
            {
                var at = _orders.Rows.FindIndex(r => r.Id == _orders.Selected);
                var next = Mathf.Clamp(at + direction, 0, _orders.Rows.Count - 1);
                if (at >= 0 && next != at) SelectOrder(_orders.Rows[next].Id);
                return;
            }
            if (Tab == NotebookTab.Letters)
            {
                MoveLetter(direction);
                return;
            }
            if (Tab == NotebookTab.Craft)
            {
                // Nada a escolher em Ofício: as setas rolam o livro-caixa, se ele não couber.
                PaperScroll.By(_left, direction * CraftStep);
                return;
            }
            if (_focusable.Count == 0) return;
            _focus = (_focus + direction + _focusable.Count) % _focusable.Count;
            ShowFocus();
            RevealFocus();
        }

        private void RevealFocus()
        {
            if (Focused is not { } i) return;
            if (i == NowIndex) PaperScroll.ToTop(_left);
            else PaperScroll.Reveal(i < _today.Later.Count ? _left : _right, _later[i]);
        }

        // O papel que o analógico direito e PageDown rolam: o que tem texto sobrando, a carta antes da página.
        private ScrollView Scrolled =>
            Tab == NotebookTab.Letters && PaperScroll.Overflows(_letterBody) ? _letterBody
            : PaperScroll.Overflows(_right) ? _right : _left;

        private void Update()
        {
            // A tecla que abriu o caderno não escolhe nada no mesmo quadro.
            if (!Shown || Time.frameCount == _shownFrame) return;
            PaperScroll.Drive(Scrolled);
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.anyKey.wasPressedThisFrame) SetPad(false);
                if (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) Close();
                else if (k.downArrowKey.wasPressedThisFrame) MoveFocus(1);
                else if (k.upArrowKey.wasPressedThisFrame) MoveFocus(-1);
                else if (k.rightArrowKey.wasPressedThisFrame) TurnLetter(1);
                else if (k.leftArrowKey.wasPressedThisFrame) TurnLetter(-1);
                else if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame ||
                         k.spaceKey.wasPressedThisFrame) ChooseFocused();
                else if (k.eKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame) NextTab(1);
                else if (k.qKey.wasPressedThisFrame) NextTab(-1);
                else if (k.digit1Key.wasPressedThisFrame) OpenTab(NotebookTab.Today);
                else if (k.digit2Key.wasPressedThisFrame) OpenTab(NotebookTab.Orders);
                else if (k.digit3Key.wasPressedThisFrame) OpenTab(NotebookTab.Letters);
                else if (k.digit4Key.wasPressedThisFrame) OpenTab(NotebookTab.Craft);
                else if (k.gKey.wasPressedThisFrame && Tab == NotebookTab.Orders) ChooseShop();
            }
            var pad = Gamepad.current;
            if (pad == null || !Shown) return;
            if (pad.buttonEast.wasPressedThisFrame) Close();
            else if (pad.buttonSouth.wasPressedThisFrame) ChooseFocused();
            else if (pad.buttonWest.wasPressedThisFrame && Tab == NotebookTab.Orders) ChooseShop();
            else if (pad.rightShoulder.wasPressedThisFrame) TabPad(1);
            else if (pad.leftShoulder.wasPressedThisFrame) TabPad(-1);
            else if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) MovePad(1);
            else if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) MovePad(-1);
            else if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) TurnPad(1);
            else if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) TurnPad(-1);
        }

        // ← e → só passam as cartas.
        private void TurnLetter(int direction)
        {
            if (Tab == NotebookTab.Letters) MoveLetter(direction);
        }

        private void TurnPad(int direction)
        {
            SetPad(true);
            TurnLetter(direction);
        }

        private void MovePad(int direction)
        {
            SetPad(true);
            MoveFocus(direction);
        }

        private void TabPad(int direction)
        {
            SetPad(true);
            NextTab(direction);
        }

        private void SetPad(bool pad)
        {
            var family = PadButtons.Family;
            if (_pad == pad && _padFamily == family) return;
            _pad = pad;
            _padFamily = family;
            ShowFocus();
        }

        private void ChooseFocused()
        {
            if (Tab == NotebookTab.Orders)
            {
                ChooseOrderStep();
                return;
            }
            if (Tab == NotebookTab.Letters)
            {
                ChooseLetterOrder();
                return;
            }
            if (Tab == NotebookTab.Craft) return;
            if (Focused is not { } i) return;
            if (i == NowIndex) ChooseStep();
            else if (i < _today.Later.Count) ChooseLater(i);
            else SelectOrder(_today.Orders[i - _today.Later.Count].Id);
        }

        private void ShowFocus()
        {
            var at = Focused;
            _button.EnableInClassList(ButtonFocusClass, at == NowIndex);
            for (var i = 0; i < _later.Count; i++) _later[i].EnableInClassList(RowFocusClass, at == i);
            Set("cad-fechar-tecla", Glyph("B"));
            Set("cad-ir-tecla", Glyph("A"));
            Set("cad-enc-ir-tecla", Glyph("A"));
            Set("cad-enc-loja-tecla", Glyph("G"));
            Set("cad-car-enc-tecla", Glyph("A"));
            _hint.Clear();
            HintText = "";
            Hint(Glyph("LB"), null);
            Hint(Glyph("RB"), _today.HintTab);
            if (Tab == NotebookTab.Orders)
            {
                Hint(ArrowKeys, _orders.HintChoose);
                if (_orders.Sheet?.Button != null) Hint(Glyph("A"), _orders.HintStep);
            }
            else if (Tab == NotebookTab.Letters)
            {
                Hint(LeftKey, null);
                Hint(RightKey, _letters.HintLetter);
                Hint(ArrowKeys, _letters.HintList);
                if (_letters.Sheet?.OrderId != null) Hint(Glyph("A"), _letters.HintOrder);
            }
            else if (Tab == NotebookTab.Today && at != null)
            {
                Hint(ArrowKeys, _today.HintChoose);
                Hint(Glyph("A"), at == NowIndex ? _today.HintStep : _today.HintOpen);
            }
            Hint(Glyph("B"), _today.HintClose);
        }

        private void Hint(string key, string text)
        {
            _hint.Add(NewLabel(key, "gw-cad__tecla"));
            HintText += (HintText.Length > 0 ? " " : "") + key;
            if (text == null) return;
            _hint.Add(NewLabel(text, "gw-cad__dica-texto"));
            HintText += " " + text;
        }

        private string Glyph(string id)
        {
            foreach (var g in _glyphs)
            {
                if (g.Id != id) continue;
                return g.Text(_pad);
            }
            return id;
        }

        private void Fill()
        {
            var t = _today;
            Set("cad-fechar-texto", t.Close);
            Set("cad-titulo", t.Title);
            Set("cad-data", Upper(t.Date));
            Set("cad-moedas", t.Coins);
            Set("cad-unidade", t.CoinsUnit);
            Set("cad-na-lata", Upper(t.InTheTin));
            Set("cad-aba-hoje", t.Heading);
            Set("cad-aba-hoje-sub", t.TabLine);
            Set("cad-aba-enc", t.OrdersTab);
            Set("cad-aba-enc-sub", t.OrdersTabLine);
            Set("cad-aba-car", t.LettersTab);
            Set("cad-aba-car-sub", t.LettersTabLine);
            Set("cad-aba-ofi", t.CraftTab);
            Set("cad-aba-ofi-sub", t.CraftTabLine);

            Set("cad-hoje", t.Heading);
            Set("cad-agora-cab", Upper(t.NowHeading));
            Set("cad-encomenda", Upper(t.OrderCaption));
            Set("cad-passo", t.Step);
            Set("cad-onde", t.Where);
            Set("cad-ir-texto", t.Button);
            Set("cad-detalhe", t.Button == null ? t.Detail : null);
            _button.style.display = t.Button == null ? DisplayStyle.None : DisplayStyle.Flex;

            _screen.Q("cad-vidro").style.display = t.Glass.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            Set("cad-vidro-cab", Upper(t.GlassHeading));
            Set("cad-vidro-nota", t.GlassNote);
            var glass = _screen.Q("cad-vidro-linhas");
            glass.Clear();
            foreach (var r in t.Glass) glass.Add(GlassLine(r));

            Set("cad-depois-cab", t.Later.Count == 0 ? null : Upper(t.LaterHeading));
            var later = _screen.Q("cad-depois");
            later.Clear();
            _later.Clear();
            for (var i = 0; i < t.Later.Count; i++)
            {
                var n = i;
                var row = Line(t.Later[i]);
                row.AddToClassList("gw-cad__linha--clica");
                row.RegisterCallback<ClickEvent>(_ => ChooseLater(n));
                _later.Add(row);
                later.Add(row);
            }
            Set("cad-pe-cab", Upper(t.FootHeading));
            Set("cad-pe", t.FootText);

            Set("cad-caminho-cab", t.ArrivalsHeading);
            Set("cad-caminho-vazio", t.Arrivals.Count == 0 ? t.ArrivalsEmpty : null);
            var arrivals = _screen.Q("cad-caminho");
            arrivals.Clear();
            foreach (var a in t.Arrivals) arrivals.Add(ArrivalLine(a));
            Set("cad-abertas-cab", t.OrdersHeading);
            Set("cad-abertas-vazio", t.Orders.Count == 0 ? t.OrdersEmpty : null);
            var orders = _screen.Q("cad-abertas");
            orders.Clear();
            foreach (var o in t.Orders)
            {
                var row = Line(o);
                row.AddToClassList("gw-cad__linha--clica");
                row.RegisterCallback<ClickEvent>(_ => SelectOrder(o.Id));
                _later.Add(row);
                orders.Add(row);
            }
            Set("cad-lata-cab", t.TinHeading);
            Set("cad-saldo", t.TinCoins);
            Set("cad-saldo-texto", t.TinLine);
        }

        // HTML: pgEnc.
        private void FillOrders()
        {
            var t = _orders;
            Set("cad-enc-cab", t.Heading);
            Set("cad-enc-conta", Upper(t.Count));
            var list = _screen.Q("cad-enc-lista");
            list.Clear();
            foreach (var r in t.Rows)
            {
                var row = Line(new NotebookRow(NotebookIcon.None, r.Title, r.Line, r.Stamp == NotebookStamp.None ? r.Right : null));
                row.AddToClassList("gw-cad__linha--clica");
                row.EnableInClassList(RowOnClass, r.Id == t.Selected);
                if (r.Id == t.Selected) PaperScroll.Reveal(_left, row);
                if (r.Stamp != NotebookStamp.None)
                {
                    var stamp = NewLabel(Upper(r.Right), "gw-cad__carimbo");
                    stamp.AddToClassList("gw-cad__carimbo--lista");
                    stamp.EnableInClassList("gw-cad__carimbo--azul", r.Stamp == NotebookStamp.New);
                    row.Add(stamp);
                }
                row.RegisterCallback<ClickEvent>(_ => SelectOrder(r.Id));
                list.Add(row);
            }
            Set("cad-enc-nota", t.ListNote);
            Set("cad-enc-completo", Upper(t.FullGame));

            var s = t.Sheet;
            Set("cad-enc-vazio", s == null ? t.Empty : null);
            _screen.Q("cad-enc-folha").style.display = s == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (s != null) FillSheet(s);
        }

        // HTML: pgOfi.
        private void FillCraft()
        {
            var t = _craft;
            Set("cad-ofi-cab", t.Heading);
            Set("cad-ofi-livro-cab", Upper(t.LedgerHeading));
            var ledger = _screen.Q("cad-ofi-livro");
            ledger.Clear();
            if (t.Ledger.Count > 0)
            {
                ledger.Add(LedgerLine(Upper(t.ColumnDay), Upper(t.ColumnReason), Upper(t.ColumnAmount), Upper(t.ColumnBalance), "gw-cad__caixa--cab"));
                if (t.Older != null) ledger.Add(NewLabel(t.Older, "gw-cad__caixa-antigos"));
                foreach (var r in t.Ledger)
                    ledger.Add(LedgerLine(r.Date, r.Reason, r.Amount, r.Balance, r.Spent ? "gw-cad__caixa--saida" : "gw-cad__caixa--entrada"));
            }
            Set("cad-ofi-livro-vazio", t.Ledger.Count == 0 ? t.LedgerEmpty : null);
            Set("cad-ofi-lata", t.Tin);

            Set("cad-ofi-nome-cab", Upper(t.TitleHeading));
            var rosettes = _screen.Q("cad-ofi-rosetas");
            rosettes.Clear();
            foreach (var reached in t.Rosettes)
            {
                var rosette = new VisualElement { pickingMode = PickingMode.Ignore };
                rosette.AddToClassList("gw-cad__roseta");
                rosette.EnableInClassList("gw-cad__roseta--on", reached);
                if (reached) rosette.generateVisualContent += DrawRosette;
                rosettes.Add(rosette);
            }
            Set("cad-ofi-nome", t.TitleLine);
            Set("cad-ofi-recortes-cab", Upper(t.CuttingsHeading));
            var cuttings = _screen.Q("cad-ofi-recortes");
            cuttings.Clear();
            for (var i = 0; i < t.Cuttings.Count; i++) cuttings.Add(Cutting(t.GazetteName, t.Cuttings[i], i));

            Set("cad-ofi-janelas-cab", t.WindowsHeading);
            Set("cad-ofi-janelas-conta", Upper(t.WindowsCount));
            var windows = _screen.Q("cad-ofi-janelas");
            windows.Clear();
            foreach (var window in t.Windows) windows.Add(Thumb(window));
            Set("cad-ofi-sei-cab", t.LessonsHeading);
            Set("cad-ofi-sei-vazio", t.Lessons.Count == 0 ? t.LessonsEmpty : null);
            var lessons = _screen.Q("cad-ofi-sei");
            lessons.Clear();
            foreach (var lesson in t.Lessons)
            {
                lessons.Add(NewLabel(lesson.Key, "gw-cad__licao-titulo"));
                lessons.Add(NewLabel(lesson.Value, "gw-cad__licao"));
            }
        }

        // HTML: GW94.recortesHtml, GWf 182c9213.
        private static VisualElement Cutting(string gazette, KeyValuePair<string, string> cutting, int index)
        {
            var paper = new VisualElement { pickingMode = PickingMode.Ignore };
            paper.AddToClassList("gw-cad__recorte");
            paper.AddToClassList(index % 2 == 1 ? "gw-cad__recorte--direita" : "gw-cad__recorte--esquerda");
            paper.Add(NewLabel(Upper(gazette), "gw-cad__recorte-jornal"));
            paper.Add(NewLabel(cutting.Key, "gw-cad__recorte-manchete"));
            paper.Add(NewLabel(cutting.Value, "gw-cad__recorte-data"));
            return paper;
        }

        private static VisualElement LedgerLine(string day, string reason, string amount, string balance, string kind)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("gw-cad__caixa");
            row.AddToClassList(kind);
            row.Add(NewLabel(day, "gw-cad__caixa-dia"));
            row.Add(NewLabel(reason, "gw-cad__caixa-motivo"));
            row.Add(NewLabel(amount, "gw-cad__caixa-valor"));
            row.Add(NewLabel(balance, "gw-cad__caixa-saldo"));
            return row;
        }

        private static VisualElement Thumb(NotebookWindowThumb t)
        {
            var thumb = new VisualElement { pickingMode = PickingMode.Ignore };
            thumb.AddToClassList("gw-cad__mini");
            var frame = new VisualElement { pickingMode = PickingMode.Ignore };
            frame.AddToClassList("gw-cad__mini-moldura");
            if (t.Picture != null)
            {
                var size = t.WindowSize * Mathf.Min(ThumbWidth / t.WindowSize.x, ThumbHeight / t.WindowSize.y);
                var picture = new VisualElement { pickingMode = PickingMode.Ignore };
                picture.AddToClassList("gw-cad__janela--pintada");
                picture.AddToClassList("gw-cad__mini-vitral");
                picture.style.width = size.x;
                picture.style.height = size.y;
                picture.style.backgroundImage = Background.FromRenderTexture(t.Picture);
                frame.Add(picture);
            }
            else
            {
                frame.generateVisualContent += DrawThumbFrame;
                frame.Add(NewLabel(t.Mark, "gw-cad__mini-marca"));
            }
            thumb.Add(frame);
            if (t.Title != null) thumb.Add(NewLabel(t.Title, "gw-cad__mini-nome"));
            return thumb;
        }

        private static void DrawThumbFrame(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.strokeColor = ThumbEdge;
            p.lineWidth = 2f;
            Dashed(p, new Vector2(1, 1), Vector2.right, ThumbWidth - 2);
            Dashed(p, new Vector2(1, ThumbHeight - 1), Vector2.right, ThumbWidth - 2);
            Dashed(p, new Vector2(1, 1), Vector2.up, ThumbHeight - 2);
            Dashed(p, new Vector2(ThumbWidth - 1, 1), Vector2.up, ThumbHeight - 2);
        }

        private static void Dashed(Painter2D p, Vector2 from, Vector2 along, float length)
        {
            for (var t = 0f; t < length; t += DashLength * 2)
            {
                p.BeginPath();
                p.MoveTo(from + along * t);
                p.LineTo(from + along * Mathf.Min(length, t + DashLength));
                p.Stroke();
            }
        }

        // O brilho fica fora do centro: um leque do ponto claro até a borda dourada.
        private static void DrawRosette(MeshGenerationContext ctx)
        {
            var box = ctx.visualElement.contentRect;
            var mesh = ctx.Allocate(RosetteSegments + 1, RosetteSegments * 3);
            mesh.SetNextVertex(new Vertex
            {
                position = new Vector3(box.x + box.width * 0.35f, box.y + box.height * 0.3f, Vertex.nearZ), tint = RosetteLight,
            });
            for (var i = 0; i < RosetteSegments; i++)
            {
                var angle = i * 2 * Mathf.PI / RosetteSegments;
                mesh.SetNextVertex(new Vertex
                {
                    position = new Vector3(box.center.x + Mathf.Cos(angle) * box.width / 2, box.center.y + Mathf.Sin(angle) * box.height / 2, Vertex.nearZ),
                    tint = RosetteGold,
                });
            }
            for (var i = 0; i < RosetteSegments; i++)
            {
                mesh.SetNextIndex(0);
                mesh.SetNextIndex((ushort)(1 + i));
                mesh.SetNextIndex((ushort)(1 + (i + 1) % RosetteSegments));
            }
        }

        // HTML: pgCar.
        private void FillLetters()
        {
            var t = _letters;
            Set("cad-aba-car-sub", t.TabLine);
            Set("cad-car-cab", t.Heading);
            Set("cad-car-conta", Upper(t.Count));
            var list = _screen.Q("cad-car-lista");
            list.Clear();
            foreach (var r in t.Rows)
            {
                var row = Line(new NotebookRow(NotebookIcon.None, r.From, r.Subject, r.Date));
                row.AddToClassList("gw-cad__linha--clica");
                row.AddToClassList("gw-cad__linha--carta");
                row.EnableInClassList(RowOnClass, r.Index == t.Selected);
                if (r.Index == t.Selected) PaperScroll.Reveal(_left, row);
                var mark = new VisualElement { pickingMode = PickingMode.Ignore };
                mark.AddToClassList("gw-cad__nova");
                mark.EnableInClassList("gw-cad__nova--lida", !r.IsNew);
                row.Insert(0, mark);
                row.RegisterCallback<ClickEvent>(_ => SelectLetter(r.Index));
                list.Add(row);
            }
            Set("cad-car-nota", t.ListNote);

            var s = t.Sheet;
            Set("cad-car-vazio", s == null ? t.Empty : null);
            _screen.Q("cad-car-folha").style.display = s == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (s == null) return;
            Set("cad-car-posicao", Upper(s.Caption));
            Set("cad-car-local", s.Place);
            Set("cad-car-saudacao", s.Greeting);
            Set("cad-car-assinatura", s.Signature);
            Set("cad-car-pe", Upper(s.Footer));
            _letterBody.Clear();
            PaperScroll.ToTop(_letterBody);
            foreach (var p in (s.Body ?? "").Split('\n'))
                if (p.Trim().Length > 0) _letterBody.Add(NewLabel(p.Trim(), "gw-cad__carta-texto"));
            FitLetter();
            Set("cad-car-enc-texto", s.OrderButton);
            _screen.Q("cad-car-enc").style.display = s.OrderId == null ? DisplayStyle.None : DisplayStyle.Flex;
            Set("cad-car-nova-texto", t.Newer);
            Set("cad-car-antiga-texto", t.Older);
            Set("cad-car-conta-pe", s.Position);
            _screen.Q("cad-car-nova").EnableInClassList(HeldClass, t.Selected == 0);
            _screen.Q("cad-car-antiga").EnableInClassList(HeldClass, t.Selected == t.Total - 1);
        }

        // HTML: "carta comprida: a letra diminui ate caber na folha (sem rolagem)". Com o texto
        // maior a menor letra também cresce, e aí a carta rola (HTML: .k-cad .letter, overflow auto).
        private void FitLetter()
        {
            var room = _letterBody.contentRect;
            if (float.IsNaN(room.width) || room.width <= 0) return;
            var scale = (float)TextLegibility.PaperPercentOf(LegibilityDocuments.Current.TextPercent) / 100f;
            var size = LargestLetter * scale;
            for (; size > SmallestLetter * scale; size -= scale)
            {
                var height = 0f;
                foreach (var child in _letterBody.Children())
                {
                    child.style.fontSize = size;
                    height += ((Label)child).MeasureTextSize(((Label)child).text, room.width, VisualElement.MeasureMode.Exactly, 0,
                        VisualElement.MeasureMode.Undefined).y + size * ParagraphGap;
                }
                if (height - size * ParagraphGap <= room.height + 2f) break;
            }
            foreach (var child in _letterBody.Children())
            {
                child.style.fontSize = size;
                child.style.marginBottom = size * ParagraphGap;
            }
        }

        private void FillSheet(NotebookOrderSheet s)
        {
            Set("cad-enc-cliente", Upper(s.Caption));
            Set("cad-enc-titulo", s.Title);
            Set("cad-enc-medida", s.Size);
            Set("cad-enc-paga", s.Pay);
            ShowWindow(s);
            var trail = _screen.Q("cad-enc-trilha");
            trail.Clear();
            foreach (var step in s.Steps) trail.Add(StepMark(step));

            Set("cad-enc-entregue", Upper(s.Delivered));
            _screen.Q("cad-enc-recibo").style.display = s.Delivered == null ? DisplayStyle.None : DisplayStyle.Flex;
            Set("cad-enc-recibo-cab", Upper(s.ReceiptHeading));
            _screen.Q("cad-enc-recibo-linha").style.display = s.ReceiptFrom == null ? DisplayStyle.None : DisplayStyle.Flex;
            Set("cad-enc-recibo-de", s.ReceiptFrom);
            Set("cad-enc-recibo-valor", s.ReceiptAmount);
            Set("cad-enc-recibo-nota", s.ReceiptNote);

            _screen.Q("cad-enc-agora").style.display = s.NoteHeading == null ? DisplayStyle.None : DisplayStyle.Flex;
            Set("cad-enc-agora-cab", Upper(s.NoteHeading));
            Set("cad-enc-passo", s.Step);
            Set("cad-enc-onde", s.Where);
            Set("cad-enc-ir-texto", s.Button);
            _screen.Q("cad-enc-ir").style.display = s.Button == null ? DisplayStyle.None : DisplayStyle.Flex;
            Set("cad-enc-detalhe", s.Button == null ? s.Detail : null);

            _screen.Q("cad-enc-vidro").style.display = s.Glass == null ? DisplayStyle.None : DisplayStyle.Flex;
            Set("cad-enc-vidro-cab", Upper(s.Glass?.Heading));
            Set("cad-enc-vidro-nota", s.Glass?.Note);
            var glass = _screen.Q("cad-enc-vidro-linhas");
            glass.Clear();
            if (s.Glass != null)
                foreach (var r in s.Glass.Rows) glass.Add(GlassLine(r));
            Set("cad-enc-loja-texto", s.ShopButton);
            _screen.Q("cad-enc-loja").style.display = s.ShopButton == null ? DisplayStyle.None : DisplayStyle.Flex;
        }

        // HTML: mini (a pintura do vitral entregue, na proporção dele) ou janela (o vão, em 150 × 190).
        private void ShowWindow(NotebookOrderSheet s)
        {
            var painted = s.Picture != null;
            var size = new Vector2(PictureWidth, PictureHeight);
            if (painted) size = s.WindowSize * Mathf.Min(PictureWidth / s.WindowSize.x, PictureHeight / s.WindowSize.y);
            _window.style.width = size.x;
            _window.style.height = size.y;
            _window.style.backgroundImage = painted
                ? Background.FromRenderTexture(s.Picture as RenderTexture)
                : new StyleBackground(StyleKeyword.None);
            _window.EnableInClassList("gw-cad__janela--pintada", painted);
            _window.MarkDirtyRepaint();
        }

        private void DrawWindow(MeshGenerationContext ctx)
        {
            var s = _orders?.Sheet;
            if (s == null || s.Picture != null || s.Silhouette == null || s.Silhouette.Length < 3) return;
            var box = new Vector2(PictureWidth, PictureHeight);
            var scale = Mathf.Min((box.x - WindowMargin) / s.WindowSize.x, (box.y - WindowMargin) / s.WindowSize.y);
            var origin = (box - s.WindowSize * scale) / 2;
            var p = ctx.painter2D;
            p.fillColor = WindowFill;
            p.lineJoin = LineJoin.Round;
            Outline(p, s.Silhouette, origin, scale);
            p.Fill();
            Dashes(p, s.Silhouette, origin, scale, new Vector2(box.x / 2, 0), Vector2.up);
            Dashes(p, s.Silhouette, origin, scale, new Vector2(0, box.y * WindowCrossHeight), Vector2.right);
            p.strokeColor = WindowEdge;
            p.lineWidth = 4f;
            Outline(p, s.Silhouette, origin, scale);
            p.Stroke();
        }

        private static void Outline(Painter2D p, Vector2[] shape, Vector2 origin, float scale)
        {
            p.BeginPath();
            p.MoveTo(origin + shape[0] * scale);
            for (var i = 1; i < shape.Length; i++) p.LineTo(origin + shape[i] * scale);
            p.ClosePath();
        }

        // A cruz tracejada, só dentro do vão (HTML: stroke-dasharray 5 5 com o clipPath da silhueta).
        private static void Dashes(Painter2D p, Vector2[] shape, Vector2 origin, float scale, Vector2 from, Vector2 along)
        {
            p.strokeColor = WindowCross;
            p.lineWidth = 1.5f;
            var length = along.x > 0 ? PictureWidth : PictureHeight;
            for (var t = 0f; t < length; t += DashLength * 2)
            {
                var a = from + along * t;
                var b = from + along * Mathf.Min(length, t + DashLength);
                if (!Inside(shape, (a - origin) / scale) || !Inside(shape, (b - origin) / scale)) continue;
                p.BeginPath();
                p.MoveTo(a);
                p.LineTo(b);
                p.Stroke();
            }
        }

        private static bool Inside(Vector2[] shape, Vector2 at)
        {
            var inside = false;
            for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
            {
                if (shape[i].y > at.y != shape[j].y > at.y &&
                    at.x < (shape[j].x - shape[i].x) * (at.y - shape[i].y) / (shape[j].y - shape[i].y) + shape[i].x)
                    inside = !inside;
            }
            return inside;
        }

        private static VisualElement StepMark(NotebookStepMark step)
        {
            var mark = new VisualElement { pickingMode = PickingMode.Ignore };
            mark.AddToClassList("gw-cad__marco");
            mark.EnableInClassList("gw-cad__marco--feito", step.Done);
            mark.EnableInClassList("gw-cad__marco--agora", step.Current && !step.Done);
            var halo = new VisualElement { pickingMode = PickingMode.Ignore };
            halo.AddToClassList("gw-cad__marco-halo");
            var disc = new VisualElement { pickingMode = PickingMode.Ignore };
            disc.AddToClassList("gw-cad__marco-bola");
            halo.Add(disc);
            mark.Add(halo);
            mark.Add(NewLabel(step.Name, "gw-cad__marco-nome"));
            return mark;
        }

        // Texto null esconde o rótulo.
        private void Set(string name, string text)
        {
            var label = _screen.Q<Label>(name);
            label.text = text ?? "";
            label.style.display = text == null ? DisplayStyle.None : DisplayStyle.Flex;
        }

        // HTML: text-transform: uppercase.
        private static string Upper(string text) => text?.ToUpperInvariant();

        private static Label NewLabel(string text, string className)
        {
            var label = new Label(text ?? "") { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }

        private static VisualElement GlassLine(NotebookGlassRow r)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("gw-cad__vidro-linha");
            if (r.Settled)
            {
                var tick = new VisualElement { pickingMode = PickingMode.Ignore };
                tick.AddToClassList("gw-cad__visto");
                tick.generateVisualContent += DrawTick;
                row.Add(tick);
            }
            var name = NewLabel(r.Name, "gw-cad__vidro-nome");
            name.EnableInClassList("gw-cad__vidro-nome--falta", !r.Settled);
            row.Add(name);
            row.Add(NewLabel(r.Amount, "gw-cad__vidro-m2"));
            row.Add(NewLabel(r.Status, "gw-cad__vidro-pe"));
            return row;
        }

        private static VisualElement Line(NotebookRow r)
        {
            var row = new VisualElement();
            row.AddToClassList("gw-cad__linha");
            if (r.Icon != NotebookIcon.None)
            {
                var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("gw-cad__icone");
                icon.generateVisualContent += ctx => DrawIcon(ctx, r.Icon);
                row.Add(icon);
            }
            var body = new VisualElement { pickingMode = PickingMode.Ignore };
            body.AddToClassList("gw-cad__linha-corpo");
            body.Add(NewLabel(r.Title, "gw-cad__linha-titulo"));
            body.Add(NewLabel(r.Line, "gw-cad__linha-sub"));
            row.Add(body);
            if (r.Right != null) row.Add(NewLabel(r.Right, "gw-cad__linha-valor"));
            return row;
        }

        private static VisualElement ArrivalLine(NotebookTag tag)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("gw-cad__etiqueta");
            row.EnableInClassList("gw-cad__etiqueta--chegou", tag.Arrived);
            row.generateVisualContent += DrawTag;
            row.Add(NewLabel(tag.Content, "gw-cad__etiqueta-texto"));
            row.Add(NewLabel(Upper(tag.Line), "gw-cad__etiqueta-linha"));
            return row;
        }

        // A luz da mesa: do centro claro a 40% × 45% até o escuro das bordas, com a cor por vértice.
        private static void DrawDesk(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (size.x <= 0 || size.y <= 0) return;
            var centre = new Vector2(size.x * 0.4f, size.y * 0.45f);
            // HTML: a elipse de 1200 × 700 num palco de 1600 × 900.
            var radius = new Vector2(size.x * 0.75f, size.y * 700f / 900f);
            var mesh = ctx.Allocate(1 + DeskSegments * 2, DeskSegments * 9);
            mesh.SetNextVertex(new Vertex { position = new Vector3(centre.x, centre.y, Vertex.nearZ), tint = DeskLight });
            for (var ring = 0; ring < 2; ring++)
            {
                for (var i = 0; i < DeskSegments; i++)
                {
                    var a = i * Mathf.PI * 2 / DeskSegments;
                    var p = centre + Vector2.Scale(radius, new Vector2(Mathf.Cos(a), Mathf.Sin(a))) * (ring == 0 ? 0.55f : 1f);
                    p = Vector2.Max(Vector2.zero, Vector2.Min(size, p));
                    mesh.SetNextVertex(new Vertex
                    {
                        position = new Vector3(p.x, p.y, Vertex.nearZ),
                        tint = ring == 0 ? DeskMiddle : DeskDark,
                    });
                }
            }
            for (var i = 0; i < DeskSegments; i++)
            {
                var j = (i + 1) % DeskSegments;
                Triangle(mesh, 0, 1 + i, 1 + j);
                Triangle(mesh, 1 + i, 1 + DeskSegments + i, 1 + DeskSegments + j);
                Triangle(mesh, 1 + i, 1 + DeskSegments + j, 1 + j);
            }
        }

        private static void DrawGutter(MeshGenerationContext ctx, bool left)
        {
            var size = ctx.visualElement.layout.size;
            if (size.x <= GutterWidth) return;
            var dark = left ? size.x : 0f;
            var clear = left ? size.x - GutterWidth : GutterWidth;
            var none = new Color(Gutter.r, Gutter.g, Gutter.b, 0);
            var x0 = Mathf.Min(dark, clear);
            var x1 = Mathf.Max(dark, clear);
            var mesh = ctx.Allocate(4, 6);
            mesh.SetNextVertex(new Vertex { position = new Vector3(x0, 0, Vertex.nearZ), tint = left ? none : Gutter });
            mesh.SetNextVertex(new Vertex { position = new Vector3(x1, 0, Vertex.nearZ), tint = left ? Gutter : none });
            mesh.SetNextVertex(new Vertex { position = new Vector3(x1, size.y, Vertex.nearZ), tint = left ? Gutter : none });
            mesh.SetNextVertex(new Vertex { position = new Vector3(x0, size.y, Vertex.nearZ), tint = left ? none : Gutter });
            Triangle(mesh, 0, 1, 2);
            Triangle(mesh, 0, 2, 3);
        }

        private static void Triangle(MeshWriteData mesh, int a, int b, int c)
        {
            mesh.SetNextIndex((ushort)a);
            mesh.SetNextIndex((ushort)b);
            mesh.SetNextIndex((ushort)c);
        }

        // HTML: clip-path polygon(16px 0, 100% 0, 100% 100%, 16px 100%, 0 50%) e o ilhó do .tag:before.
        private static void DrawTag(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            var p = ctx.painter2D;
            p.fillColor = ctx.visualElement.resolvedStyle.color;
            p.BeginPath();
            p.MoveTo(new Vector2(16, 0));
            p.LineTo(new Vector2(size.x, 0));
            p.LineTo(size);
            p.LineTo(new Vector2(16, size.y));
            p.LineTo(new Vector2(0, size.y / 2));
            p.ClosePath();
            p.Fill();
            Disc(p, new Vector2(16.5f, size.y / 2), 6.5f, EyeletRing);
            Disc(p, new Vector2(16.5f, size.y / 2), 4.5f, Eyelet);
        }

        private static void Disc(Painter2D p, Vector2 centre, float radius, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.Arc(centre, radius, 0f, 360f);
            p.Fill();
        }

        private static void DrawTick(MeshGenerationContext ctx) =>
            Stroke(ctx, Green, 2.2f, false, new Vector2(1, 8), new Vector2(5, 12), new Vector2(13, 2));

        private static void DrawIcon(MeshGenerationContext ctx, NotebookIcon icon)
        {
            switch (icon)
            {
                case NotebookIcon.Letter:
                    Stroke(ctx, Ink, 1.6f, true, new Vector2(2, 3), new Vector2(20, 3), new Vector2(20, 15), new Vector2(2, 15));
                    Stroke(ctx, Ink, 1.6f, false, new Vector2(2, 3), new Vector2(11, 10), new Vector2(20, 3));
                    break;
                case NotebookIcon.Gallery:
                    Stroke(ctx, Ink, 1.6f, true, new Vector2(11, 1), new Vector2(19, 9), new Vector2(11, 17), new Vector2(3, 9));
                    var p = ctx.painter2D;
                    p.fillColor = Ink;
                    p.BeginPath();
                    p.MoveTo(new Vector2(11, 5));
                    p.LineTo(new Vector2(15, 9));
                    p.LineTo(new Vector2(11, 13));
                    p.LineTo(new Vector2(7, 9));
                    p.ClosePath();
                    p.Fill();
                    break;
                case NotebookIcon.Clock:
                    var c = ctx.painter2D;
                    c.strokeColor = Ink;
                    c.lineWidth = 1.6f;
                    c.BeginPath();
                    c.Arc(new Vector2(11, 9), 7.5f, 0f, 360f);
                    c.Stroke();
                    Stroke(ctx, Ink, 1.6f, false, new Vector2(11, 1.5f), new Vector2(11, 9), new Vector2(18, 9));
                    break;
            }
        }

        private static void Stroke(MeshGenerationContext ctx, Color color, float width, bool closed, params Vector2[] points)
        {
            var p = ctx.painter2D;
            p.strokeColor = color;
            p.lineWidth = width;
            p.BeginPath();
            p.MoveTo(points[0]);
            for (var i = 1; i < points.Length; i++) p.LineTo(points[i]);
            if (closed) p.ClosePath();
            p.Stroke();
        }
    }
}
