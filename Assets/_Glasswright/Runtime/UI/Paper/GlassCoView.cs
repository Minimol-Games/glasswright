using System;
using System.Collections.Generic;
using System.Globalization;
using Glasswright.Core.Characters;
using Glasswright.Core.Counter;
using Glasswright.Core.Options;
using Glasswright.Framework.Input;
using Glasswright.UI.Hud;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E02 · o balcão da Merrowby Glass Co.: a prateleira com as 14 folhas, o gaveteiro das ferramentas, a lista do
    /// caderno, o Sr. Hale, a bandeja, o livro de pedidos e a sineta. A tela só mostra a <see cref="GlassCoPage"/> e
    /// repassa os toques: as setas escolhem, + e − (RB e LB) mudam a quantidade, Enter (A) põe no pedido, Tab (X) troca
    /// entre a prateleira e o livro, Del ou X (LT) risca, P (Y) toca a sineta, M (View) mostra a pasta de Bath, Espaço (RT)
    /// passa a fala e Esc (B) volta. HTML: GWL8, SCR.loja.
    /// </summary>
    public sealed class GlassCoView : MonoBehaviour
    {
        private const string HiddenClass = "gw-loja--oculto";
        private const string TallClass = "gw-loja--alta";
        private const string ButtonFocusClass = "gw-cad__botao--foco";
        private const string StoppedClass = "gw-loja__parado";
        private const string HollowClass = "gw-loja__vazado";
        private const int SquareCount = 10;

        // Mais que isso não cabe legível dentro da figura: as legendas descem para baixo dela.
        private const int CaptionsInside = 3;

        // A folha com as margens, e a divisória do vão (GlassCo.uss).
        private const float SheetPitch = 35f;
        private const float BayBorder = 6f;

        // HTML: S.H > 950, o Sr. Hale maior no 16:10.
        private const float TallStage = 950f;

        [SerializeField] private UIDocument _document;

        [Tooltip("Os glifos das teclas: A, B, less, more, tab, pay, del, gallery e talk (HTML: KEY).")]
        [SerializeField] private HudKeyGlyph[] _glyphs = new HudKeyGlyph[0];

        [Tooltip("O corpo do Sr. Hale (HTML: GWRET hale, #corpo).")]
        [SerializeField] private VectorImage _body;

        [Tooltip("As cabeças do Sr. Hale, na ordem do HaleFace (HTML: GWRET hale, #cabeca).")]
        [SerializeField] private VectorImage[] _faces = new VectorImage[0];

        [Tooltip("As mesmas de olhos fechados; vazia onde a expressão já fecha os olhos.")]
        [SerializeField] private VectorImage[] _closedFaces = new VectorImage[0];

        [Tooltip("O Sr. Hale não respira (A10).")]
        [SerializeField] private bool _reducedMotion;

        [Tooltip("A figura de cada ferramenta, na ordem das gavetas (HTML: icoCanvas).")]
        [SerializeField] private Texture2D[] _toolPictures = new Texture2D[0];

        private VisualElement _screen;
        private VisualElement _stage;
        private GlassCoPage _page;
        private GlassCoActions _actions;
        private bool _pad;
        private PadFamily _padFamily;
        private BlinkClock _blink;
        private VisualElement _haleBody;
        private VisualElement _haleHead;
        private double _haleSince;
        private int _shownFrame = -1;

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        /// <summary>O que está na tela (testes).</summary>
        internal GlassCoPage Page => _page;

        /// <summary>Movimento reduzido: o Sr. Hale não respira (A10).</summary>
        public bool ReducedMotion
        {
            get => _reducedMotion;
            set => _reducedMotion = value;
        }

        /// <summary>A cabeça do Sr. Hale à vista, para ver se ele pisca (testes).</summary>
        internal VectorImage HaleHead { get; private set; }

        /// <summary>A linha das teclas por extenso (testes).</summary>
        internal string HintText { get; private set; }

        /// <summary>O texto de um rótulo pelo nome no UXML, ou null escondido (testes).</summary>
        internal string TextOf(string name)
        {
            var label = _screen.Q<Label>(name);
            for (VisualElement e = label; e != null; e = e.parent)
                if (e.style.display == DisplayStyle.None) return null;
            return label.text;
        }

        // HTML: o box-shadow de #rack, #gav, .paper e #tray. A parede e o balcão cobrem o palco e recebem a sombra do que está neles.
        private static void CastShadows(VisualElement root)
        {
            VisualElement wall = root.Q("loja-parede"), counter = root.Q("loja-balcao"), book = root.Q("loja-livro");
            PaperShadow.On(wall, root.Q("loja-estante"), new Vector2(0, 10), 24, 0.45f);
            PaperShadow.On(wall, root.Q(className: "gw-loja__gavetas"), new Vector2(0, 10), 24, 0.45f);
            PaperShadow.On(wall, root.Q(className: "gw-loja__cartaz"), new Vector2(0, 14), 30, 0.45f);
            PaperShadow.On(counter, book, new Vector2(0, 14), 30, 0.45f);
            // HTML: o box-shadow de .fala, que cai na lista e na parede; o Sr. Hale é o irmão que vem depois da lista.
            PaperShadow.On(root.Q("loja-hale"), root.Q("loja-fala"), new Vector2(0, 6), 16, 0.35f);
            foreach (var paper in new[] { root.Q(className: "gw-loja__etiqueta"), root.Q(className: "gw-loja__pergunta-papel") })
                PaperShadow.Under(paper, new Vector2(0, 14), 30, 0.45f);
            var tray = root.Q(className: "gw-loja__bandeja");
            tray.generateVisualContent += ctx => InsetShade.Draw(ctx, 0, 30, 0.4f);
            root.Query(className: "gw-loja__papel").ForEach(paper => paper.generateVisualContent += PaperSheet.DrawLoose);
        }

        // As linhas são mais altas que as do HTML, e a fala do Sr. Hale cobria o fim da lista: ela desce o que faltar.
        private static void KeepTheListInSight(VisualElement root)
        {
            VisualElement list = root.Q("loja-lista"), rows = root.Q("loja-lista-linhas"), foot = root.Q("loja-lista-pe");
            VisualElement speech = root.Q("loja-fala"), hale = root.Q("loja-hale"), counter = root.Q("loja-balcao");
            void Fit(GeometryChangedEvent _)
            {
                var end = string.IsNullOrEmpty(((Label)foot).text) ? rows.layout.yMax : foot.layout.yMax;
                speech.style.translate = new Translate(0, SpeechDrop(list.layout.y + end, speech.layout, counter.layout.y));
                hale.MarkDirtyRepaint();
            }
            foreach (var element in new[] { list, rows, foot, speech }) element.RegisterCallback<GeometryChangedEvent>(Fit);
        }

        /// <summary>Quanto a fala desce para a lista aparecer inteira, sem encostar no balcão.</summary>
        internal static float SpeechDrop(float listEnd, Rect speech, float counterTop)
        {
            const float Gap = 8, AboveCounter = 14;
            return Mathf.Clamp(listEnd + Gap - speech.yMin, 0, Mathf.Max(0, counterTop - AboveCounter - speech.yMax));
        }

        private void OnEnable()
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root == null) return;
            _screen = root.Q("loja-tela");
            _stage = root.Q("loja-palco");
            _haleBody = root.Q("loja-hale-corpo");
            _haleHead = root.Q("loja-hale-cabeca");
            if (_body != null) _haleBody.style.backgroundImage = Background.FromVectorImage(_body);
            HaleHead = null;
            _stage.RegisterCallback<GeometryChangedEvent>(_ => _screen.EnableInClassList(TallClass, _stage.layout.height > TallStage));
            root.Q<Button>("loja-fechar").clicked += () => _actions?.Leave?.Invoke();
            root.Q<Button>("loja-por").clicked += () =>
            {
                if (_page != null && _page.TrayEnabled) _actions?.Add?.Invoke();
            };
            root.Q<Button>("loja-sineta").clicked += () =>
            {
                if (_page != null && _page.BellEnabled) _actions?.Press?.Invoke(CounterKey.Pay);
            };
            root.Q<Button>("loja-galeria-ir").clicked += () => _actions?.Gallery?.Invoke();
            root.Q<Button>("loja-pagar").clicked += () =>
            {
                if (_page != null && _page.AskPayEnabled) _actions?.Answer?.Invoke(true);
            };
            root.Q<Button>("loja-sair").clicked += () => _actions?.Answer?.Invoke(false);
            root.Q("loja-fala").RegisterCallback<ClickEvent>(_ => _actions?.Talk?.Invoke());
            root.Q("loja-parede").generateVisualContent += GlassCoArt.DrawWall;
            root.Q("loja-balcao").generateVisualContent += GlassCoArt.DrawCounter;
            CastShadows(root);
            KeepTheListInSight(root);
            root.Q("loja-lista").generateVisualContent += GlassCoArt.DrawTornList;
            root.Q("loja-sineta-desenho").generateVisualContent += GlassCoArt.DrawBell;
            root.Q("loja-gavetas-placa").generateVisualContent += GlassCoArt.DrawBrass;
            root.Q("loja-bandeja-vidro").generateVisualContent += ctx =>
            {
                if (_page != null) GlassSheetArt.Draw(ctx, _page.TraySheet);
            };
        }

        /// <summary>Abre o balcão.</summary>
        public void Show(GlassCoPage page, bool pad, GlassCoActions actions)
        {
            if (_screen == null) OnEnable();
            _actions = actions;
            _pad = pad;
            _shownFrame = Time.frameCount;
            _haleSince = Time.realtimeSinceStartupAsDouble;
            _blink ??= new BlinkClock(() => UnityEngine.Random.value);
            _blink.Start(_haleSince, BlinkClock.FirstBlinkBust);
            _screen.RemoveFromClassList(HiddenClass);
            Refresh(page);
        }

        /// <summary>Redesenha tudo (HTML: draw).</summary>
        public void Refresh(GlassCoPage page)
        {
            _page = page;
            Set("loja-fechar-texto", page.Close);
            Set("loja-titulo", page.Title);
            Set("loja-sub", Caps(page.Subtitle));
            Set("loja-moedas", page.Coins);
            Set("loja-unidade", page.CoinsUnit);
            Set("loja-na-lata", Caps(page.InTheTin));
            FillRack();
            FillDrawers();
            Set("loja-cartaz-cab", Caps(page.SignHeading));
            Set("loja-cartaz-vidro", page.SignGlass);
            Set("loja-cartaz-ferramentas", page.SignTools);
            FillList();
            FillTray();
            FillBook();
            Set("loja-fala-texto", page.Speech);
            MoveHale();
            var bell = _screen.Q("loja-sineta");
            bell.EnableInClassList("gw-loja__sineta--parada", !page.BellEnabled);
            Set("loja-sineta-texto", page.Bell);
            Set("loja-sineta-nota", page.BellNote);
            FillQuestion();
            ShowKeys();
        }

        public void Close()
        {
            if (!Shown) return;
            _screen.AddToClassList(HiddenClass);
            _actions = null;
        }

        // HTML: GWRET.monta (piscar), gwRetResp (1,2% de altura no corpo) e gwRetResp2 (1,5 de 480 na cabeça).
        private void MoveHale()
        {
            var now = Time.realtimeSinceStartupAsDouble;
            var i = (int)_page.Face;
            var closed = _blink != null && _blink.IsClosed(now) && i < _closedFaces.Length ? _closedFaces[i] : null;
            var head = closed != null ? closed : i < _faces.Length ? _faces[i] : null;
            if (head != null && head != HaleHead)
            {
                HaleHead = head;
                _haleHead.style.backgroundImage = Background.FromVectorImage(head);
            }
            var breath = _reducedMotion ? 0 : (float)BreathCycle.At(now - _haleSince);
            _haleBody.style.scale = new Scale(new Vector3(1, 1 + 0.012f * breath, 1));
            _haleHead.style.translate = new Translate(0, Length.Percent(-1.5f / 480 * 100 * breath));
        }

        private void Update()
        {
            if (Shown && _page != null) MoveHale();
            // O clique ou a tecla que abriu a loja não escolhe nada no mesmo quadro.
            if (!Shown || Time.frameCount == _shownFrame) return;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.anyKey.wasPressedThisFrame) SetPad(false);
                if (KeyboardKey(k) is { } key) _actions?.Press?.Invoke(key);
                else if (k.mKey.wasPressedThisFrame && _page.BookGallery != null) _actions?.Gallery?.Invoke();
            }
            var pad = Gamepad.current;
            if (pad == null || !Shown) return;
            var button = PadKey(pad);
            var gallery = pad.selectButton.wasPressedThisFrame;
            if (button == null && !gallery) return;
            SetPad(true);
            if (button is { } b) _actions?.Press?.Invoke(b);
            else if (_page.BookGallery != null) _actions?.Gallery?.Invoke();
        }

        private static CounterKey? KeyboardKey(Keyboard k)
        {
            if (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) return CounterKey.Back;
            if (k.leftArrowKey.wasPressedThisFrame) return CounterKey.Left;
            if (k.rightArrowKey.wasPressedThisFrame) return CounterKey.Right;
            if (k.upArrowKey.wasPressedThisFrame) return CounterKey.Up;
            if (k.downArrowKey.wasPressedThisFrame) return CounterKey.Down;
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) return CounterKey.Confirm;
            if (k.spaceKey.wasPressedThisFrame) return CounterKey.Talk;
            if (k.tabKey.wasPressedThisFrame) return CounterKey.SwitchLevel;
            if (k.deleteKey.wasPressedThisFrame || k.xKey.wasPressedThisFrame) return CounterKey.CrossOut;
            if (k.pKey.wasPressedThisFrame) return CounterKey.Pay;
            if (k.equalsKey.wasPressedThisFrame || k.numpadPlusKey.wasPressedThisFrame) return CounterKey.More;
            if (k.minusKey.wasPressedThisFrame || k.numpadMinusKey.wasPressedThisFrame) return CounterKey.Less;
            return null;
        }

        private static CounterKey? PadKey(Gamepad pad)
        {
            if (pad.buttonEast.wasPressedThisFrame) return CounterKey.Back;
            if (pad.buttonSouth.wasPressedThisFrame) return CounterKey.Confirm;
            if (pad.buttonWest.wasPressedThisFrame) return CounterKey.SwitchLevel;
            if (pad.buttonNorth.wasPressedThisFrame) return CounterKey.Pay;
            if (pad.rightShoulder.wasPressedThisFrame) return CounterKey.More;
            if (pad.leftShoulder.wasPressedThisFrame) return CounterKey.Less;
            if (pad.leftTrigger.wasPressedThisFrame) return CounterKey.CrossOut;
            if (pad.rightTrigger.wasPressedThisFrame) return CounterKey.Talk;
            if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) return CounterKey.Left;
            if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) return CounterKey.Right;
            if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) return CounterKey.Up;
            if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) return CounterKey.Down;
            return null;
        }

        private void SetPad(bool pad)
        {
            var family = PadButtons.Family;
            if (_pad == pad && _padFamily == family) return;
            _pad = pad;
            _padFamily = family;
            ShowKeys();
        }

        // ---------- a prateleira e o gaveteiro ----------

        // HTML: drawWall. As folhas de lugar par no vão são mais altas (:nth-child(2n), que conta o bilhete).
        private void FillRack()
        {
            var rack = _screen.Q("loja-estante");
            rack.Clear();
            for (var b = 0; b < _page.Bays.Count; b++)
            {
                var bay = _page.Bays[b];
                var box = Add(rack, "gw-loja__vao");
                box.style.minWidth = bay.Sheets.Count * SheetPitch + BayBorder;
                box.EnableInClassList("gw-loja__vao--ultimo", b == _page.Bays.Count - 1);
                for (var i = 0; i < bay.Sheets.Count; i++)
                {
                    var sheet = bay.Sheets[i];
                    var button = NewButton("gw-loja__folha", () => _actions?.Sheet?.Invoke(sheet.RackIndex));
                    button.EnableInClassList("gw-loja__folha--alta", i % 2 == (bay.Note != null ? 0 : 1));
                    button.EnableInClassList("gw-loja__folha--on", sheet.On);
                    button.EnableInClassList("gw-loja__folha--livro", sheet.InBook);
                    var glass = Add(button, "gw-loja__vidro");
                    glass.style.backgroundColor = GlassSheetArt.ColorOf(sheet.Sheet);
                    glass.generateVisualContent += ctx => GlassSheetArt.Draw(ctx, sheet.Sheet);
                    if (bay.Note != null) Add(button, "gw-loja__laco").generateVisualContent += GlassCoArt.DrawBow;
                    Add(button, "gw-loja__contorno");
                    box.Add(button);
                }
                if (bay.Note != null) box.Add(NewLabel(bay.Note, "gw-loja__nota"));
                // O nome fica num filho: o desenho do latão cobriria o texto do próprio elemento.
                var plate = Add(box, "gw-loja__latao");
                plate.AddToClassList("gw-loja__placa");
                plate.generateVisualContent += GlassCoArt.DrawBrass;
                plate.Add(NewLabel(bay.Name, "gw-loja__latao-texto"));
            }
        }

        private void FillDrawers()
        {
            Set("loja-gavetas-cab", _page.ToolsHeading);
            var rows = _screen.Q("loja-gavetas-linhas");
            rows.Clear();
            for (var i = 0; i < _page.Drawers.Count; i++)
            {
                var index = i;
                var drawer = _page.Drawers[i];
                var button = NewButton("gw-loja__gaveta", () => _actions?.Drawer?.Invoke(index));
                button.EnableInClassList("gw-loja__gaveta--on", drawer.On);
                button.EnableInClassList("gw-loja__gaveta--livro", drawer.InBook);
                button.EnableInClassList("gw-loja__gaveta--levada", drawer.Gone);
                Add(button, "gw-loja__puxador");
                button.Add(NewLabel(drawer.Name, "gw-loja__gaveta-nome"));
                button.Add(NewLabel(drawer.Status, "gw-loja__gaveta-preco"));
                rows.Add(button);
            }
        }

        // ---------- a lista do caderno ----------

        // HTML: drawCola.
        private void FillList()
        {
            Set("loja-lista-cab", Caps(_page.ListHeading));
            Set("loja-lista-titulo", _page.ListTitle);
            Set("loja-lista-sub", _page.ListSubtitle);
            Set("loja-lista-pe", _page.ListFoot);
            _screen.Q("loja-lista-pe").EnableInClassList("gw-loja__lista-pe--bom", _page.ListFootGood);
            var rows = _screen.Q("loja-lista-linhas");
            rows.Clear();
            foreach (var row in _page.List)
            {
                var button = NewButton("gw-loja__lista-linha", () => _actions?.Sheet?.Invoke(row.RackIndex));
                button.EnableInClassList("gw-loja__lista-linha--baixa", !_page.ListCanTick);
                button.EnableInClassList("gw-loja__lista-linha--on", row.On);
                button.EnableInClassList("gw-loja__lista-linha--feita", row.Done);
                if (_page.ListCanTick) Add(button, "gw-loja__visto").generateVisualContent += ctx => GlassCoArt.DrawTick(ctx, row.Done);
                var name = Add(button, "gw-loja__lista-nome-caixa");
                name.Add(NewLabel(row.Name, "gw-loja__lista-nome"));
                if (row.Done) Add(name, "gw-loja__risco");
                button.Add(NewLabel(row.Amount, "gw-loja__lista-quanto"));
                rows.Add(button);
            }
        }

        // ---------- a bandeja ----------

        // HTML: drawTray.
        private void FillTray()
        {
            var glass = _page.TraySheet >= 0;
            var sheet = _screen.Q("loja-bandeja-vidro");
            Show(sheet, glass);
            Show(_screen.Q("loja-bandeja-figura"), !glass);
            if (glass)
            {
                sheet.style.backgroundColor = GlassSheetArt.ColorOf(_page.TraySheet);
                sheet.MarkDirtyRepaint();
            }
            else if (_page.TrayTool >= 0 && _page.TrayTool < _toolPictures.Length)
            {
                _screen.Q("loja-bandeja-imagem").style.backgroundImage = _toolPictures[_page.TrayTool];
            }
            var captions = _screen.Q("loja-bandeja-legendas");
            captions.Clear();
            captions.EnableInClassList("gw-loja__legendas--fora", _page.TrayCaptions.Length > CaptionsInside);
            foreach (var c in _page.TrayCaptions) captions.Add(NewLabel(c, "gw-loja__legenda"));

            Set("loja-peca-cab", Caps(_page.TrayHeading));
            Set("loja-peca-nome", _page.TrayName);
            Set("loja-peca-nota", _page.TrayNote);
            Set("loja-peca-detalhe", _page.TrayDetail);
            Set("loja-peca-total", _page.TrayTotal);
            Set("loja-por-texto", _page.TrayButton);
            var button = _screen.Q("loja-por");
            button.EnableInClassList(StoppedClass, !_page.TrayEnabled);
            button.EnableInClassList(HollowClass, _page.TrayEnabled && _page.TrayCrossesOut);
            FillSquares(glass);
        }

        // HTML: .qs, dez quadros de 0,1 m².
        private void FillSquares(bool glass)
        {
            var squares = _screen.Q("loja-quadros");
            squares.Clear();
            Show(squares, glass);
            if (!glass) return;
            var tenths = _page.TrayTenths;
            squares.Add(NewStep(false, () => _actions?.Tenths?.Invoke(tenths - 1)));
            for (var i = 1; i <= SquareCount; i++)
            {
                var amount = i;
                var square = NewButton("gw-loja__quadro", () => _actions?.Tenths?.Invoke(amount));
                if (i <= tenths) square.generateVisualContent += ctx => GlassCoArt.DrawCross(ctx, GlassCoArt.BlueInk);
                squares.Add(square);
            }
            squares.Add(NewStep(true, () => _actions?.Tenths?.Invoke(tenths + 1)));
        }

        private static Button NewStep(bool more, Action clicked)
        {
            var button = NewButton("gw-loja__passo", clicked);
            button.generateVisualContent += ctx => GlassCoArt.DrawSign(ctx, more);
            return button;
        }

        // ---------- o livro de pedidos ----------

        // HTML: drawBook.
        private void FillBook()
        {
            _screen.Q("loja-livro").EnableInClassList("gw-loja__livro--foco", _page.BookFocused);
            Set("loja-livro-cab", Caps(_page.BookHeading));
            var paid = _page.Stamp != null;
            Show(_screen.Q("loja-livro-aberto"), !paid);
            Show(_screen.Q("loja-recibo"), paid);
            Set("loja-carimbo", _page.Stamp);
            Set("loja-recibo-total", _page.PaidTotal);
            Set("loja-recibo-vidro", _page.PaidGlass);
            Set("loja-recibo-ferramentas", _page.PaidTools);
            Set("loja-recibo-itens", _page.PaidItems);
            Set("loja-assinatura", _page.Signature);

            Set("loja-livro-vazio", _page.BookEmpty);
            Set("loja-livro-nota", _page.BookNote);
            Show(_screen.Q("loja-galeria"), _page.BookGallery != null);
            Set("loja-galeria-texto", _page.BookGallery);
            Set("loja-galeria-ir-texto", _page.BookGalleryButton);
            var rows = _screen.Q("loja-livro-linhas");
            rows.Clear();
            for (var i = 0; i < _page.Book.Count; i++)
            {
                var line = _page.BookFirstLine + i;
                var row = NewBookRow(_page.Book[i]);
                var remove = NewButton("gw-loja__riscar", () => _actions?.CrossOut?.Invoke(line));
                remove.generateVisualContent += ctx => GlassCoArt.DrawCross(ctx, GlassCoArt.RedInk);
                row.Add(remove);
                rows.Add(row);
            }
            var totals = _screen.Q("loja-livro-somas");
            totals.Clear();
            for (var i = 0; i < _page.Totals.Count; i++)
            {
                var row = NewBookRow(_page.Totals[i]);
                row.EnableInClassList("gw-loja__pedido--forte", i == 0);
                row.EnableInClassList("gw-loja__pedido--falta", _page.BookShort && i == _page.Totals.Count - 1);
                totals.Add(row);
            }
        }

        private static VisualElement NewBookRow(GlassCoRow data)
        {
            var row = new VisualElement();
            row.AddToClassList("gw-loja__pedido");
            row.EnableInClassList("gw-loja__pedido--on", data.On);
            row.Add(NewLabel(data.Name, "gw-loja__pedido-nome"));
            if (data.Amount != null) row.Add(NewLabel(data.Amount, "gw-loja__pedido-quanto"));
            row.Add(NewLabel(data.Price, "gw-loja__pedido-preco"));
            return row;
        }

        // ---------- a saída e as teclas ----------

        // HTML: drawAsk.
        private void FillQuestion()
        {
            Show(_screen.Q("loja-pergunta"), _page.Asking);
            Set("loja-pergunta-cab", Caps(_page.AskHeading));
            Set("loja-pergunta-titulo", _page.AskTitle);
            Set("loja-pergunta-texto", _page.AskText);
            Set("loja-pagar-texto", _page.AskPay);
            Set("loja-sair-texto", _page.AskLeave);
            var pay = _screen.Q("loja-pagar");
            pay.EnableInClassList(StoppedClass, !_page.AskPayEnabled);
            pay.EnableInClassList(ButtonFocusClass, !_page.AskLeaveFocused);
            _screen.Q("loja-sair").EnableInClassList(ButtonFocusClass, _page.AskLeaveFocused);
        }

        private void ShowKeys()
        {
            Set("loja-fechar-tecla", Glyph("B"));
            Set("loja-por-tecla", _page.TrayEnabled ? Glyph("A") : null);
            Set("loja-galeria-tecla", Glyph("gallery"));
            Set("loja-sineta-tecla", Glyph("pay"));
            // Com o gamepad não há clique: o rótulo diz a tecla que passa a fala.
            Set("loja-fala-quem", Caps(!_page.HasMoreToSay ? _page.Speaker
                : _pad ? _page.Speaker + " \u00B7 " + Glyph("talk") : _page.SpeakerMore));
            var hint = _screen.Q("loja-dica");
            hint.Clear();
            var text = new List<string>();
            foreach (var h in _page.Hints)
            {
                foreach (var id in h.Key)
                {
                    var key = Glyph(id);
                    hint.Add(NewLabel(key, "gw-cad__tecla"));
                    text.Add(key);
                }
                hint.Add(NewLabel(h.Value, "gw-loja__dica-texto"));
                text.Add(h.Value);
            }
            HintText = string.Join(" ", text);
        }

        // As setas não têm glifo por dispositivo: o próprio id é o desenho.
        private string Glyph(string id)
        {
            foreach (var g in _glyphs)
            {
                if (g.Id != id) continue;
                return g.Text(_pad);
            }
            return id;
        }

        private void Set(string name, string text)
        {
            var label = _screen.Q<Label>(name);
            label.text = text ?? "";
            Show(label, text != null);
        }

        private static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        // HTML: text-transform: uppercase.
        private static string Caps(string text) => text?.ToUpper(CultureInfo.InvariantCulture);

        private static VisualElement Add(VisualElement parent, string className)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.AddToClassList(className);
            parent.Add(e);
            return e;
        }

        private static Label NewLabel(string text, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }

        private static Button NewButton(string className, Action clicked)
        {
            var button = new Button(clicked) { focusable = false };
            button.AddToClassList(className);
            return button;
        }
    }
}
