using System;
using System.Collections.Generic;
using System.Globalization;
using Glasswright.Core.Options;
using Glasswright.Framework.Input;
using Glasswright.UI.Hud;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E06 · a estante de pranchas: uma folha por prancha em andamento, com a fita da encomenda ou da galeria, e a ficha da
    /// escolhida (ou da que está debaixo do ponteiro). A tela só mostra a <see cref="BoardShelfPage"/> e repassa os toques:
    /// setas escolhem, Enter (A) faz a ação da ficha, Del desfaz e Esc (B) volta. HTML: SCR.pran.
    /// </summary>
    public sealed class BoardShelfView : MonoBehaviour
    {
        private const string HiddenClass = "gw-pran--oculto";

        [SerializeField] private UIDocument _document;

        [Tooltip("Os glifos das teclas: A, B e del (HTML: KEY).")]
        [SerializeField] private HudKeyGlyph[] _glyphs = new HudKeyGlyph[0];

        private VisualElement _screen;
        private BoardShelfPage _page;
        private BoardShelfActions _actions;
        private bool _pad;
        private PadFamily _padFamily;
        private int _shownFrame = -1;
        private int _hovered = -1;

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        /// <summary>Uma pergunta por cima da tela fica com as teclas.</summary>
        public bool Waiting { get; set; }

        /// <summary>O que está na tela (testes).</summary>
        internal BoardShelfPage Page => _page;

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

        private void OnEnable()
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root == null) return;
            _screen = root.Q("pran-tela");
            _screen.generateVisualContent += PaperDesk.Draw;
            var sheet = root.Q(className: "gw-pran__ficha");
            sheet.generateVisualContent += PaperSheet.DrawLoose;
            // HTML: o box-shadow de .paper e .pr.
            PaperShadow.Under(sheet, new Vector2(0, 14), 30, 0.45f);
            PaperShadow.UnderChildren(root.Q("pran-fila"), new Vector2(0, 12), 24, 0.45f);
            root.Q<Button>("pran-fechar").clicked += () => _actions?.Leave?.Invoke();
            root.Q<Button>("pran-levar").clicked += () => _actions?.Main?.Invoke();
            root.Q<Button>("pran-desfazer").clicked += () => _actions?.Undo?.Invoke();
            root.Q("pran-fila").RegisterCallback<PointerLeaveEvent>(_ => Hover(-1));
        }

        /// <summary>Abre a tela.</summary>
        public void Show(BoardShelfPage page, bool pad, BoardShelfActions actions)
        {
            if (_screen == null) OnEnable();
            _actions = actions;
            _pad = pad;
            _shownFrame = Time.frameCount;
            Waiting = false;
            _screen.RemoveFromClassList(HiddenClass);
            Refresh(page);
        }

        /// <summary>Redesenha tudo (HTML: draw).</summary>
        public void Refresh(BoardShelfPage page)
        {
            _page = page;
            _hovered = -1;
            Set("pran-fechar-texto", page.Close);
            Set("pran-titulo", page.Title);
            Set("pran-sub", Caps(page.Subtitle));
            Set("pran-moedas", page.Coins);
            Set("pran-unidade", page.CoinsUnit);
            Set("pran-na-lata", Caps(page.InTheTin));
            var row = _screen.Q("pran-fila");
            row.Clear();
            for (var i = 0; i < page.Cards.Count; i++) row.Add(NewCard(page.Cards[i], i));
            FillSheet();
            ShowKeys();
        }

        public void Close()
        {
            if (!Shown) return;
            _screen.AddToClassList(HiddenClass);
            // As pinturas são do App: a tela fechada não segura nenhuma.
            _screen.Q("pran-fila").Clear();
            _actions = null;
        }

        private void Update()
        {
            // O clique ou a tecla que abriu a tela não escolhe nada no mesmo quadro.
            if (!Shown || Waiting || Time.frameCount == _shownFrame) return;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.anyKey.wasPressedThisFrame) SetPad(false);
                if (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) _actions?.Leave?.Invoke();
                else if (k.rightArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) _actions?.Move?.Invoke(1);
                else if (k.leftArrowKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) _actions?.Move?.Invoke(-1);
                else if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
                    _actions?.Main?.Invoke();
                else if (k.deleteKey.wasPressedThisFrame) _actions?.Undo?.Invoke();
            }
            var pad = Gamepad.current;
            if (pad == null || !Shown || Waiting) return;
            var next = pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame
                || pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame;
            var back = pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame
                || pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame;
            if (next || back || pad.buttonEast.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame
                || pad.buttonWest.wasPressedThisFrame) SetPad(true);
            if (pad.buttonEast.wasPressedThisFrame) _actions?.Leave?.Invoke();
            else if (next) _actions?.Move?.Invoke(1);
            else if (back) _actions?.Move?.Invoke(-1);
            else if (pad.buttonSouth.wasPressedThisFrame) _actions?.Main?.Invoke();
            else if (pad.buttonWest.wasPressedThisFrame) _actions?.Undo?.Invoke();
        }

        private void SetPad(bool pad)
        {
            var family = PadButtons.Family;
            if (_pad == pad && _padFamily == family) return;
            _pad = pad;
            _padFamily = family;
            ShowKeys();
        }

        // HTML: mouseover e mouseleave: a ficha mostra a prancha debaixo do ponteiro, sem escolher.
        private void Hover(int index)
        {
            if (_hovered == index) return;
            _hovered = index;
            FillSheet();
        }

        private VisualElement NewCard(BoardShelfCard card, int index)
        {
            var tile = NewButton("gw-pran__folha", () => _actions?.Select?.Invoke(index));
            PaperShadow.Follow(tile);
            tile.RegisterCallback<PointerEnterEvent>(_ => Hover(index));
            tile.EnableInClassList("gw-pran__folha--par", index % 2 == 1);
            tile.EnableInClassList("gw-pran__folha--on", index == _page.Selected);
            Add(tile, "gw-pran__contorno");
            if (card.New)
            {
                tile.AddToClassList("gw-pran__folha--nova");
                Add(tile, "gw-pran__tracejado").generateVisualContent += BoardShelfArt.DrawDashes;
                Add(tile, "gw-pran__mais").generateVisualContent += BoardShelfArt.DrawPlus;
                tile.Add(NewLabel(card.Name, "gw-pran__nova-nome"));
                tile.Add(NewLabel(card.Note, "gw-pran__nome"));
                return tile;
            }
            var picture = Add(Add(tile, "gw-pran__figura"), "gw-pran__pintura");
            if (card.Picture != null) picture.style.backgroundImage = Background.FromRenderTexture(card.Picture);
            if (card.Percent is { } percent) Add(Add(tile, "gw-pran__trilho"), "gw-pran__feito").style.width = Length.Percent(percent);
            if (card.Name != null) tile.Add(NewLabel(card.Name, "gw-pran__nome"));
            var ribbon = Add(tile, "gw-pran__fita");
            if (card.Order) ribbon.generateVisualContent += BoardShelfArt.DrawOrderRibbon;
            else ribbon.generateVisualContent += BoardShelfArt.DrawGalleryRibbon;
            return tile;
        }

        private void FillSheet()
        {
            var chosen = _hovered < 0 || _hovered == _page.Selected;
            var card = _page.Cards[chosen ? _page.Selected : _hovered];
            Set("pran-cab", Caps(card.Heading));
            Set("pran-nome", card.Title);
            Set("pran-lugar", card.Subtitle);
            Set("pran-texto", card.Text);
            Set("pran-pequeno", card.SmallText);
            var facts = _screen.Q("pran-fatos");
            facts.Clear();
            foreach (var fact in card.Facts)
            {
                var line = Add(facts, "gw-pran__fato");
                line.Add(NewLabel(Caps(fact.Key), "gw-pran__fato-nome"));
                line.Add(NewLabel(fact.Value, "gw-pran__fato-valor"));
            }
            Show(_screen.Q("pran-levar"), card.MainButton != null);
            Set("pran-levar-texto", card.MainButton);
            Show(_screen.Q("pran-desfazer"), card.UndoButton != null);
            Set("pran-desfazer-texto", card.UndoButton);
            Set("pran-aviso", chosen ? _page.Message : null);
        }

        private void ShowKeys()
        {
            Set("pran-fechar-tecla", Glyph("B"));
            Set("pran-levar-tecla", Glyph("A"));
            Set("pran-desfazer-tecla", Glyph("del"));
            var hint = _screen.Q("pran-dica");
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
            label.AddToClassList("gw-pran__texto");
            return label;
        }

        // As teclas trazem as margens do Notebook.uss, que o gw-pran__texto zeraria.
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
