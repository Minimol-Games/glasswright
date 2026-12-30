using System;
using System.Collections.Generic;
using System.Globalization;
using Glasswright.Core.House;
using Glasswright.Core.Options;
using Glasswright.Framework.Input;
using Glasswright.UI.Hud;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E05 · as ferramentas da Ada: o painel com o que ela tem, a ficha da escolhida, o cartão da Glass Co. e as lições da
    /// bancada. A tela só mostra a <see cref="ToolShelfPage"/> e repassa os toques: setas escolhem, Enter (A) usa ou guarda,
    /// G (X) vai à Glass Co. e Esc (B) volta. HTML: SCR.ferr.
    /// </summary>
    public sealed class ToolShelfView : MonoBehaviour
    {
        private const string HiddenClass = "gw-ferr--oculto";

        // HTML: a classe g2 da grade, com mais de uma linha.
        private const int OneRow = 4;

        [SerializeField] private UIDocument _document;

        [Tooltip("Os glifos das teclas: A, B e g (HTML: KEY).")]
        [SerializeField] private HudKeyGlyph[] _glyphs = new HudKeyGlyph[0];

        [Tooltip("A figura pequena de cada ferramenta, na ordem do ToolShelf.All (HTML: icoCanvas).")]
        [SerializeField] private Texture2D[] _icons = new Texture2D[0];

        [Tooltip("A figura da ficha, na mesma ordem (HTML: DEMOS).")]
        [SerializeField] private Texture2D[] _pictures = new Texture2D[0];

        private VisualElement _screen;
        private ScrollView _sheet;
        private ToolShelfPage _page;
        private ToolShelfActions _actions;
        private bool _pad;
        private PadFamily _padFamily;
        private int _shownFrame = -1;
        private ToolDemoFrame _demo;

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        /// <summary>A demonstração da ficha (testes).</summary>
        internal ToolDemoFrame Demo => _demo;

        /// <summary>O que está na tela (testes).</summary>
        internal ToolShelfPage Page => _page;

        /// <summary>A linha das teclas por extenso (testes).</summary>
        internal string HintText { get; private set; }

        /// <summary>Toca na placa de uma lição (testes).</summary>
        internal void OpenLesson(string cardId) => _actions?.Lesson?.Invoke(cardId);

        /// <summary>O texto de um rótulo pelo nome no UXML, ou null escondido (testes).</summary>
        internal string TextOf(string name)
        {
            var label = _screen.Q<Label>(name);
            for (VisualElement e = label; e != null; e = e.parent)
                if (e.style.display == DisplayStyle.None) return null;
            return label.text;
        }

        private const float BoardFrame = 8;

        private void OnEnable()
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root == null) return;
            _screen = root.Q("ferr-tela");
            _sheet = root.Q<ScrollView>("ferr-ficha");
            _demo = new ToolDemoFrame(root.Q("ferr-demo"));
            root.Q<Button>("ferr-fechar").clicked += () => _actions?.Leave?.Invoke();
            root.Q<Button>("ferr-convite").clicked += GoToTheShop;
            root.Q<Button>("ferr-chave").clicked += () => _actions?.Toggle?.Invoke();
            _screen.generateVisualContent += PaperDesk.Draw;
            _sheet.generateVisualContent += PaperSheet.DrawLoose;
            root.Q("ferr-convite").generateVisualContent += PaperSheet.DrawLoose;
            // HTML: o box-shadow de #board, .paper, .tool e .ada.
            PaperShadow.Under(root.Q(className: "gw-ferr__painel"), new Vector2(0, 14), 30, 0.5f);
            PaperShadow.Under(_sheet, new Vector2(0, 14), 30, 0.45f);
            PaperShadow.Under(root.Q("ferr-convite"), new Vector2(0, 14), 30, 0.45f);
            PaperShadow.UnderChildren(root.Q("ferr-grade"), new Vector2(0, 6), 12, 0.4f);
            PaperShadow.Under(root.Q("ferr-ada"), new Vector2(0, 3), 6, 0.2f);
            root.Q("ferr-furos").generateVisualContent += ctx => InsetShade.Draw(ctx, BoardFrame, 60, 0.4f);
            root.Q("ferr-furos").generateVisualContent += ToolShelfArt.DrawHoles;
            root.Q("ferr-fachada").generateVisualContent += ToolShelfArt.DrawShopFront;
            root.Q("ferr-fio").generateVisualContent += RecordCatalogueArt.DrawRowLine;
        }

        /// <summary>Abre a tela.</summary>
        public void Show(ToolShelfPage page, bool pad, ToolShelfActions actions)
        {
            if (_screen == null) OnEnable();
            _actions = actions;
            _pad = pad;
            _shownFrame = Time.frameCount;
            _screen.RemoveFromClassList(HiddenClass);
            _demo.Restart();
            Refresh(page);
        }

        /// <summary>Redesenha tudo (HTML: draw).</summary>
        public void Refresh(ToolShelfPage page)
        {
            PaperScroll.ToTop(_sheet);
            _page = page;
            Set("ferr-fechar-texto", page.Close);
            Set("ferr-titulo", page.Title);
            Set("ferr-sub", Caps(page.Subtitle));
            Set("ferr-moedas", page.Coins);
            Set("ferr-unidade", page.CoinsUnit);
            Set("ferr-na-lata", Caps(page.InTheTin));
            FillBoard();
            FillSheet();
            ShowKeys();
        }

        public void Close()
        {
            if (!Shown) return;
            _screen.AddToClassList(HiddenClass);
            _demo.Stop();
            _actions = null;
        }

        private void Update()
        {
            // O clique ou a tecla que abriu a tela não escolhe nada no mesmo quadro.
            if (!Shown || Time.frameCount == _shownFrame) return;
            PaperScroll.Drive(_sheet);
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.anyKey.wasPressedThisFrame) SetPad(false);
                if (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) _actions?.Leave?.Invoke();
                else if (k.rightArrowKey.wasPressedThisFrame) _actions?.Move?.Invoke(1, 0);
                else if (k.leftArrowKey.wasPressedThisFrame) _actions?.Move?.Invoke(-1, 0);
                else if (k.downArrowKey.wasPressedThisFrame) _actions?.Move?.Invoke(0, 1);
                else if (k.upArrowKey.wasPressedThisFrame) _actions?.Move?.Invoke(0, -1);
                else if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
                    _actions?.Toggle?.Invoke();
                else if (k.gKey.wasPressedThisFrame) GoToTheShop();
            }
            var pad = Gamepad.current;
            if (pad == null || !Shown) return;
            var right = pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame;
            var left = pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame;
            var down = pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame;
            var up = pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame;
            if (right || left || down || up || pad.buttonEast.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame
                || pad.buttonWest.wasPressedThisFrame) SetPad(true);
            if (pad.buttonEast.wasPressedThisFrame) _actions?.Leave?.Invoke();
            else if (right) _actions?.Move?.Invoke(1, 0);
            else if (left) _actions?.Move?.Invoke(-1, 0);
            else if (down) _actions?.Move?.Invoke(0, 1);
            else if (up) _actions?.Move?.Invoke(0, -1);
            else if (pad.buttonSouth.wasPressedThisFrame) _actions?.Toggle?.Invoke();
            else if (pad.buttonWest.wasPressedThisFrame) GoToTheShop();
        }

        // HTML: fechada a loja, ou sem nada para comprar, a tecla G não faz nada.
        private void GoToTheShop()
        {
            if (_page.InviteButton != null) _actions?.Shop?.Invoke();
        }

        private void SetPad(bool pad)
        {
            var family = PadButtons.Family;
            if (_pad == pad && _padFamily == family) return;
            _pad = pad;
            _padFamily = family;
            ShowKeys();
        }

        private void FillBoard()
        {
            Set("ferr-conta", Caps(_page.Count));
            var grid = _screen.Q("ferr-grade");
            grid.EnableInClassList("gw-ferr__grade--duas", _page.Tools.Count > OneRow);
            grid.Clear();
            foreach (var tool in _page.Tools) grid.Add(NewTool(tool));

            var lessons = _screen.Q("ferr-licoes");
            Show(lessons, _page.Lessons.Count > 0);
            Set("ferr-licoes-cab", Caps(_page.LessonsHeading));
            var list = _screen.Q("ferr-licoes-lista");
            list.Clear();
            foreach (var lesson in _page.Lessons)
            {
                var button = NewButton("gw-ferr__licao", () => _actions?.Lesson?.Invoke(lesson.Key));
                button.generateVisualContent += GlassCoArt.DrawBrass;
                button.Add(NewLabel(lesson.Value, "gw-ferr__placa-texto"));
                list.Add(button);
            }

            var invite = _screen.Q("ferr-convite");
            Show(invite, _page.InviteName != null);
            invite.EnableInClassList("gw-ferr__convite--vivo", _page.InviteButton != null);
            Set("ferr-convite-cab", Caps(_page.InviteHeading));
            Set("ferr-convite-nome", _page.InviteName);
            Set("ferr-convite-texto", _page.InviteText);
            Show(_screen.Q("ferr-convite-ir"), _page.InviteButton != null);
            Set("ferr-convite-ir-texto", _page.InviteButton);
        }

        private VisualElement NewTool(ToolShelfItem tool)
        {
            var coming = tool.State == ToolShelfState.OnTheWay;
            var tile = NewButton("gw-ferr__peca", () => _actions?.Select?.Invoke(tool.Id));
            tile.EnableInClassList("gw-ferr__peca--on", tool.Selected);
            tile.EnableInClassList("gw-ferr__peca--vem", coming);
            PaperShadow.Follow(tile);
            Add(tile, "gw-ferr__prego");
            var figure = Add(tile, "gw-ferr__figura");
            figure.style.backgroundImage = At(_icons, tool.Index);
            // HTML: .tool canvas; a que vem pelo correio não tem sombra.
            if (!coming) PaperShadow.Under(figure, new Vector2(0, 6), 10, 0.4f);
            tile.Add(NewLabel(Caps(tool.Source), "gw-ferr__origem"));
            if (coming)
            {
                var tag = Add(tile, "gw-ferr__etiqueta");
                tag.generateVisualContent += ToolShelfArt.DrawTag;
                tag.Add(NewLabel(tool.Name, "gw-ferr__etiqueta-nome"));
                tag.Add(NewLabel(tool.Tag, "gw-ferr__etiqueta-texto"));
            }
            else
            {
                var plate = Add(tile, "gw-ferr__placa");
                plate.generateVisualContent += GlassCoArt.DrawBrass;
                plate.Add(NewLabel(tool.Name, "gw-ferr__placa-texto"));
            }
            if (tool.Stamp != null) tile.Add(NewLabel(Caps(tool.Stamp), "gw-ferr__nova"));
            return tile;
        }

        private void FillSheet()
        {
            _demo.ReducedMotion = _page.ReducedMotion;
            _demo.Show(_page.Demo, At(_pictures, _page.Picture), _page.PictureCaptions, _page.DemoCaptions);
            Set("ferr-demo-rotulo", Caps(_page.PictureLabel));
            Set("ferr-nome", _page.Name);
            Set("ferr-faz", _page.Does);
            Set("ferr-onde-cab", Caps(_page.WhereHeading));
            Set("ferr-onde", _page.Where);
            Set("ferr-chama-cab", Caps(_page.CallHeading));
            Set("ferr-chama", _page.Call);
            Set("ferr-chama-tecla", _page.CallKey);
            Set("ferr-chama-depois", _page.CallAfter);
            Set("ferr-veio-cab", Caps(_page.SourceHeading));
            Set("ferr-veio", _page.Source);
            Set("ferr-ada", _page.AdaNote);
            Set("ferr-vem-cab", Caps(_page.ComingHeading));
            Set("ferr-vem", _page.Coming);
            var knob = _screen.Q("ferr-chave");
            Show(knob, _page.Switch != null);
            knob.EnableInClassList("gw-ferr__chave--on", _page.InUse);
            Set("ferr-chave-texto", _page.Switch);
            Set("ferr-chave-ajuda", _page.SwitchHelp);
            Show(_screen.Q("ferr-pe"), _page.FootNote != null);
            Set("ferr-rodape", _page.FootNote);
        }

        private void ShowKeys()
        {
            Set("ferr-fechar-tecla", Glyph("B"));
            Set("ferr-convite-tecla", Glyph("g"));
            Set("ferr-chave-tecla", Glyph("A"));
            var hint = _screen.Q("ferr-dica");
            hint.Clear();
            var text = new List<string>();
            foreach (var h in _page.Hints)
            {
                foreach (var id in h.Key)
                {
                    var key = Glyph(id);
                    hint.Add(NewHint(key, "gw-cad__tecla"));
                    text.Add(key);
                }
                hint.Add(NewHint(h.Value, "gw-loja__dica-texto"));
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

        private static Texture2D At(Texture2D[] pictures, int i) => i >= 0 && i < pictures.Length ? pictures[i] : null;

        private static VisualElement Add(VisualElement parent, string className)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.AddToClassList(className);
            parent.Add(e);
            return e;
        }

        private static Label NewLabel(string text, string className)
        {
            var label = NewHint(text, className);
            label.AddToClassList("gw-ferr__texto");
            return label;
        }

        // As teclas trazem as margens do Notebook.uss, que o gw-ferr__texto zeraria.
        private static Label NewHint(string text, string className)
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
