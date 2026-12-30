using System;
using System.Collections.Generic;
using System.Globalization;
using Glasswright.Core.Options;
using Glasswright.Framework.Input;
using Glasswright.UI.Hud;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E09 · a pasta da galeria: os desenhos à esquerda; o corte, o tamanho, o preço e o botão à direita. A tela só mostra a
    /// <see cref="GalleryFolderPage"/> e repassa os toques: as setas andam pelos quatro grupos, Enter (A) escolhe o que está em
    /// foco e Esc (B) volta. HTML: T07, NV.pastaVestir e NV.pastaCortes.
    /// </summary>
    public sealed class GalleryFolderView : MonoBehaviour
    {
        private const string HiddenClass = "gw-pasta--oculto";
        private const string FocusClass = "gw-pasta__com-foco";
        private const int DesignColumns = 3;
        private const int CutColumns = 5;

        private static readonly Color Lock = new Color32(122, 98, 67, 255);

        [SerializeField] private UIDocument _document;

        [Tooltip("Os glifos das teclas: A e B.")]
        [SerializeField] private HudKeyGlyph[] _glyphs = new HudKeyGlyph[0];

        private readonly List<VisualElement> _designs = new List<VisualElement>();
        private readonly List<VisualElement> _cuts = new List<VisualElement>();
        private readonly List<VisualElement> _sizes = new List<VisualElement>();
        private VisualElement _screen;
        private GalleryFolderPage _page;
        private GalleryFolderActions _actions;
        private Group _group;
        private int _index;
        private int _hoveredCut = -1;
        private int _hoveredSize = -1;
        private bool _pad;
        private PadFamily _padFamily;
        private int _shownFrame = -1;

        private enum Group { Designs, Cuts, Sizes, Main }

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        /// <summary>O que está na tela (testes).</summary>
        internal GalleryFolderPage Page => _page;

        /// <summary>O pé de um elemento, em pontos da tela (testes).</summary>
        internal float BottomOf(string name) => _screen.Q(name).worldBound.yMax;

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
            _screen = root.Q("pasta-tela");
            _screen.generateVisualContent += FolderPaper.Draw;
            var back = root.Q<Button>("pasta-fechar");
            back.generateVisualContent += BackButtonArt.Draw;
            back.clicked += () => _actions?.Leave?.Invoke();
            // HTML: .t07-card, 0 4px 10px rgba(20,12,6,.3).
            PaperShadow.UnderChildren(root.Q("pasta-grade"), new Vector2(0, 4), 10, 0.3f);
            root.Q<Button>("pasta-levar").clicked += () => _actions?.Main?.Invoke();
        }

        /// <summary>Abre a tela, com o foco no botão (HTML: focoInicial).</summary>
        public void Show(GalleryFolderPage page, bool pad, GalleryFolderActions actions)
        {
            if (_screen == null) OnEnable();
            _actions = actions;
            _pad = pad;
            _shownFrame = Time.frameCount;
            _group = page.MainButton != null ? Group.Main : Group.Designs;
            _index = page.MainButton != null ? 0 : Math.Max(0, page.Designs.FindIndex(d => d.Selected));
            _screen.RemoveFromClassList(HiddenClass);
            Refresh(page);
        }

        /// <summary>Redesenha tudo; o foco fica onde estava.</summary>
        public void Refresh(GalleryFolderPage page)
        {
            _page = page;
            _hoveredCut = _hoveredSize = -1;
            Set("pasta-titulo", page.Title);
            Set("pasta-sub", page.Subtitle);
            Set("pasta-bilhete", page.AdasNote);
            Set("pasta-escolhido", page.DesignName);
            var chosen = page.Designs.Find(d => d.Selected)?.Picture;
            _screen.Q("pasta-previa").style.backgroundImage = chosen != null
                ? new StyleBackground(Background.FromRenderTexture(chosen)) : new StyleBackground(StyleKeyword.None);
            Set("pasta-cortes-rotulo", Caps(page.CutsHeading));
            Set("pasta-tamanho-rotulo", Caps(page.SizeHeading));
            Set("pasta-fixo", page.FixedSize);
            Set("pasta-paga", page.Pays);
            Set("pasta-vidro-cab", Caps(page.GlassHeading));
            Set("pasta-vidro", page.Glass);
            Set("pasta-situacao", page.GlassState);
            _screen.Q("pasta-situacao").EnableInClassList("gw-pasta__situacao--tem", page.GlassEnough);
            Show(_screen.Q("pasta-risco"), page.GlassHeading != null);
            Set("pasta-levar-texto", page.MainButton);
            Show(_screen.Q("pasta-levar"), page.MainButton != null);
            Set("pasta-aviso", page.Message);
            var extras = _screen.Q("pasta-extras");
            extras.Clear();
            foreach (var extra in page.Extras) extras.Add(NewLabel(extra, "gw-pasta__extra"));
            Fill(_screen.Q("pasta-grade"), _designs, page.Designs.Count, NewDesign);
            Fill(_screen.Q("pasta-cortes"), _cuts, page.Cuts.Count, NewCut);
            var sizes = _screen.Q("pasta-tamanhos");
            Fill(sizes, _sizes, page.Sizes.Count, NewSize);
            var giant = page.Sizes.FindIndex(s => s.Giant);
            if (giant >= 0) sizes.Insert(giant, NewLabel(Caps(page.GiantsHeading), "gw-pasta__gigantes"));
            Show(sizes, page.Sizes.Count > 0);
            // O botão sumiu, ou o corte novo tem menos tamanhos.
            if (_group == Group.Main && page.MainButton == null) Focus(Group.Designs, page.Designs.FindIndex(d => d.Selected));
            else if (_group == Group.Sizes && page.Sizes.Count == 0) Focus(Group.Cuts, page.Cuts.FindIndex(c => c.Selected));
            else ShowFocus();
            ShowKeys();
        }

        public void Close()
        {
            if (!Shown) return;
            _screen.AddToClassList(HiddenClass);
            // As pinturas são do App: a tela fechada não segura nenhuma.
            _screen.Q("pasta-grade").Clear();
            _screen.Q("pasta-previa").style.backgroundImage = new StyleBackground(StyleKeyword.None);
            _designs.Clear();
            _actions = null;
        }

        private void Update()
        {
            // O clique ou a tecla que abriu a tela não escolhe nada no mesmo quadro.
            if (!Shown || Time.frameCount == _shownFrame) return;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.anyKey.wasPressedThisFrame) SetPad(false);
                if (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) _actions?.Leave?.Invoke();
                else if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) Press();
                else Walk(k.leftArrowKey, k.rightArrowKey, k.upArrowKey, k.downArrowKey);
            }
            var pad = Gamepad.current;
            if (pad == null || !Shown) return;
            if (pad.buttonEast.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame) SetPad(true);
            if (pad.buttonEast.wasPressedThisFrame) _actions?.Leave?.Invoke();
            else if (pad.buttonSouth.wasPressedThisFrame) Press();
            else if (Walk(pad.dpad.left, pad.dpad.right, pad.dpad.up, pad.dpad.down) ||
                     Walk(pad.leftStick.left, pad.leftStick.right, pad.leftStick.up, pad.leftStick.down)) SetPad(true);
        }

        private bool Walk(ButtonControl left, ButtonControl right, ButtonControl up, ButtonControl down)
        {
            if (left.wasPressedThisFrame) Move(-1, 0);
            else if (right.wasPressedThisFrame) Move(1, 0);
            else if (up.wasPressedThisFrame) Move(0, -1);
            else if (down.wasPressedThisFrame) Move(0, 1);
            else return false;
            return true;
        }

        private void Press()
        {
            switch (_group)
            {
                case Group.Designs: _actions?.SelectDesign?.Invoke(_index); break;
                case Group.Cuts: _actions?.SelectCut?.Invoke(_index); break;
                case Group.Sizes: _actions?.SelectSize?.Invoke(_index); break;
                default: _actions?.Main?.Invoke(); break;
            }
        }

        // Os desenhos ficam à esquerda; à direita, de cima para baixo, os cortes, os tamanhos e o botão.
        private void Move(int x, int y)
        {
            var columns = _group switch { Group.Designs => DesignColumns, Group.Cuts => CutColumns, _ => int.MaxValue };
            var count = Count(_group);
            var column = _index % columns;
            if (x > 0 && column + 1 < columns && _index + 1 < count) Focus(_group, _index + 1);
            else if (x > 0 && _group == Group.Designs) Focus(Group.Cuts, _page.Cuts.FindIndex(c => c.Selected));
            else if (x < 0 && column > 0) Focus(_group, _index - 1);
            else if (x < 0 && _group != Group.Designs) Focus(Group.Designs, _page.Designs.FindIndex(d => d.Selected));
            else if (y != 0 && columns != int.MaxValue && _index + y * columns >= 0 && _index + y * columns < count)
                Focus(_group, _index + y * columns);
            else if (y > 0 && _group == Group.Cuts) FocusBelowTheCuts();
            else if (y > 0 && _group == Group.Sizes && _page.MainButton != null) Focus(Group.Main, 0);
            else if (y < 0 && _group == Group.Sizes) Focus(Group.Cuts, Count(Group.Cuts) - CutColumns);
            else if (y < 0 && _group == Group.Main)
            {
                if (_page.Sizes.Count > 0) Focus(Group.Sizes, _page.Sizes.FindIndex(s => s.Selected));
                else Focus(Group.Cuts, Count(Group.Cuts) - CutColumns);
            }
        }

        private void FocusBelowTheCuts()
        {
            if (_page.Sizes.Count > 0) Focus(Group.Sizes, _page.Sizes.FindIndex(s => s.Selected));
            else if (_page.MainButton != null) Focus(Group.Main, 0);
        }

        private int Count(Group group) => group switch
        {
            Group.Designs => _page.Designs.Count,
            Group.Cuts => _page.Cuts.Count,
            Group.Sizes => _page.Sizes.Count,
            _ => 1,
        };

        private void Focus(Group group, int index)
        {
            _group = group;
            _index = Math.Max(0, index);
            ShowFocus();
        }

        private void ShowFocus()
        {
            Mark(_designs, Group.Designs);
            Mark(_cuts, Group.Cuts);
            Mark(_sizes, Group.Sizes);
            _screen.Q("pasta-levar").EnableInClassList(FocusClass, _group == Group.Main);
            ShowTips();
        }

        private void Mark(List<VisualElement> items, Group group)
        {
            for (var i = 0; i < items.Count; i++) items[i].EnableInClassList(FocusClass, _group == group && _index == i);
        }

        // HTML: mostra() no foco e no ponteiro: o corte ou tamanho fechado diz como abre.
        private void ShowTips()
        {
            var cut = _hoveredCut >= 0 ? _hoveredCut : _group == Group.Cuts ? _index : -1;
            var opens = cut >= 0 ? _page.Cuts[cut].Tip : null;
            Set("pasta-tarja", opens == null ? Caps(_page.CutsStamp) : null);
            Set("pasta-legenda", opens ?? _page.CutsNote);
            var size = _hoveredSize >= 0 ? _hoveredSize : _group == Group.Sizes ? _index : -1;
            var tip = _screen.Q<Label>("pasta-tamanho-legenda");
            tip.text = (size >= 0 && size < _page.Sizes.Count ? _page.Sizes[size].Tip : null) ?? "";
        }

        private void SetPad(bool pad)
        {
            var family = PadButtons.Family;
            if (_pad == pad && _padFamily == family) return;
            _pad = pad;
            _padFamily = family;
            ShowKeys();
        }

        private void ShowKeys()
        {
            Set("pasta-levar-tecla", Glyph("A"));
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

        private static void Fill(VisualElement parent, List<VisualElement> items, int count, Func<int, VisualElement> make)
        {
            parent.Clear();
            items.Clear();
            for (var i = 0; i < count; i++)
            {
                var item = make(i);
                Add(item, "gw-pasta__foco");
                items.Add(item);
                parent.Add(item);
            }
        }

        private VisualElement NewDesign(int index)
        {
            var design = _page.Designs[index];
            var card = NewButton("gw-pasta__cartao", Group.Designs, index);
            card.EnableInClassList("gw-pasta__cartao--on", design.Selected);
            PaperShadow.Follow(card);
            var picture = Add(card, "gw-pasta__pintura");
            if (design.Picture != null) picture.style.backgroundImage = Background.FromRenderTexture(design.Picture);
            card.Add(NewLabel(design.Name, "gw-pasta__nome"));
            card.Add(NewLabel(design.Sold, "gw-pasta__vendas"));
            return card;
        }

        private VisualElement NewCut(int index)
        {
            var cut = _page.Cuts[index];
            var button = NewButton("gw-pasta__corte", Group.Cuts, index);
            button.EnableInClassList("gw-pasta__corte--on", cut.Selected);
            button.EnableInClassList("gw-pasta__corte--fechado", !cut.Open);
            Add(button, "gw-pasta__desenho").AddToClassList("gw-pasta__desenho--" + cut.Id + (cut.Open ? "" : "-fechado"));
            var name = NewLabel(cut.Name, "gw-pasta__corte-nome");
            name.EnableInClassList("gw-pasta__corte-nome--fechado", !cut.Open);
            button.Add(name);
            button.RegisterCallback<PointerEnterEvent>(_ => HoverCut(index));
            button.RegisterCallback<PointerLeaveEvent>(_ => HoverCut(-1));
            return button;
        }

        private VisualElement NewSize(int index)
        {
            var size = _page.Sizes[index];
            var button = NewButton("gw-pasta__tamanho", Group.Sizes, index);
            button.EnableInClassList("gw-pasta__tamanho--on", size.Selected);
            button.EnableInClassList("gw-pasta__tamanho--fechado", !size.Open);
            if (!size.Open) Add(button, "gw-pasta__cadeado").generateVisualContent += DrawLock;
            var pieces = NewLabel(size.Pieces, "gw-pasta__pecas");
            pieces.EnableInClassList("gw-pasta__pecas--fechado", !size.Open);
            button.Add(pieces);
            if (size.Price != null) button.Add(NewLabel(size.Price, "gw-pasta__preco"));
            button.RegisterCallback<PointerEnterEvent>(_ => HoverSize(index));
            button.RegisterCallback<PointerLeaveEvent>(_ => HoverSize(-1));
            return button;
        }

        private void HoverCut(int index)
        {
            _hoveredCut = index;
            ShowTips();
        }

        private void HoverSize(int index)
        {
            _hoveredSize = index;
            ShowTips();
        }

        // HTML: o ícone "cadeado".
        private static void DrawLock(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!RecordCatalogueArt.IsDrawable(size)) return;
            var p = ctx.painter2D;
            p.strokeColor = Lock;
            p.lineWidth = 1.6f;
            var top = size.y * 0.45f;
            p.BeginPath();
            p.MoveTo(new Vector2(1, top));
            p.LineTo(new Vector2(size.x - 1, top));
            p.LineTo(new Vector2(size.x - 1, size.y - 1));
            p.LineTo(new Vector2(1, size.y - 1));
            p.ClosePath();
            p.Stroke();
            p.BeginPath();
            p.MoveTo(new Vector2(size.x * 0.25f, top));
            p.Arc(new Vector2(size.x / 2, top - 2), size.x * 0.25f, 180, 360);
            p.LineTo(new Vector2(size.x * 0.75f, top));
            p.Stroke();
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
            label.AddToClassList("gw-pasta__texto");
            label.AddToClassList(className);
            return label;
        }

        // O clique também leva o foco, para as setas seguirem dali.
        private Button NewButton(string className, Group group, int index)
        {
            var button = new Button(() =>
            {
                Focus(group, index);
                Press();
            }) { focusable = false };
            button.AddToClassList(className);
            return button;
        }
    }
}
