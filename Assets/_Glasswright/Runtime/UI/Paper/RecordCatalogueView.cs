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
    /// E04 · o catálogo de discos por correspondência: o gramofone e o gabinete à esquerda; à direita o catálogo aberto, com
    /// a lista, o disco escolhido e o cupom. A tela só mostra a <see cref="CataloguePage"/> e repassa os toques: setas
    /// escolhem o disco e viram a página, Enter (A) anota ou risca, P (Y) envia o cupom, Tab (X) troca entre o catálogo e o
    /// gabinete, M (View) mostra a pasta de Bath e Esc (B) volta. HTML: SCR.discos.
    /// </summary>
    public sealed class RecordCatalogueView : MonoBehaviour
    {
        private const string HiddenClass = "gw-disco--oculto";
        private const string FocusClass = "gw-disco__foco";
        private const string StoppedClass = "gw-disco__parado";

        // O disco da casa ocupa a linha de baixo inteira.
        private const int SlotsPerRow = 6;

        [SerializeField] private UIDocument _document;

        [Tooltip("Os glifos das teclas: A, B, tab, pay e gallery (HTML: KEY).")]
        [SerializeField] private HudKeyGlyph[] _glyphs = new HudKeyGlyph[0];

        private VisualElement _screen;
        private CataloguePage _page;
        private CatalogueActions _actions;
        private bool _pad;
        private PadFamily _padFamily;
        private int _shownFrame = -1;

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        /// <summary>O que está na tela (testes).</summary>
        internal CataloguePage Page => _page;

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
            _screen = root.Q("disco-tela");
            _screen.generateVisualContent += PaperDesk.Draw;
            // HTML: o box-shadow de .rack e .paper.
            PaperShadow.Under(root.Q(className: "gw-disco__gabinete"), new Vector2(0, 12), 24, 0.5f);
            foreach (var paper in new[] { root.Q(className: "gw-disco__catalogo"), root.Q(className: "gw-disco__canhoto-papel") })
            {
                paper.generateVisualContent += PaperSheet.DrawLoose;
                PaperShadow.Under(paper, new Vector2(0, 14), 30, 0.45f);
            }
            root.Q<Button>("disco-fechar").clicked += () => _actions?.Leave?.Invoke();
            root.Q<Button>("disco-pagina-antes").clicked += () => _actions?.Page?.Invoke(_page.PageIndex - 1);
            root.Q<Button>("disco-pagina-depois").clicked += () => _actions?.Page?.Invoke(_page.PageIndex + 1);
            root.Q<Button>("disco-anotar").clicked += () =>
            {
                if (_page.NoteEnabled) _actions?.Note?.Invoke();
            };
            root.Q<Button>("disco-enviar").clicked += () =>
            {
                if (_page.SendEnabled) _actions?.Post?.Invoke();
            };
            root.Q<Button>("disco-galeria").clicked += () => _actions?.Gallery?.Invoke();
            root.Q<Button>("disco-guardar").clicked += () => _actions?.KeepReceipt?.Invoke();
            root.Q("disco-grande").generateVisualContent += ctx =>
            {
                if (_page != null) RecordCatalogueArt.DrawRecord(ctx, _page.RecordColor);
            };
            root.Q("disco-dobra").generateVisualContent += RecordCatalogueArt.DrawFold;
            root.Q("disco-etiqueta").generateVisualContent += RecordCatalogueArt.DrawTag;
            root.Q("disco-tesoura").generateVisualContent += RecordCatalogueArt.DrawScissors;
            root.Q("disco-picote").generateVisualContent +=
                ctx => RecordCatalogueArt.DrawDashes(ctx, new Color32(140, 115, 80, 255), 2, 7, 5);
        }

        /// <summary>Abre o catálogo.</summary>
        public void Show(CataloguePage page, bool pad, CatalogueActions actions)
        {
            if (_screen == null) OnEnable();
            _actions = actions;
            _pad = pad;
            _shownFrame = Time.frameCount;
            _screen.RemoveFromClassList(HiddenClass);
            Refresh(page);
        }

        /// <summary>Redesenha tudo (HTML: draw).</summary>
        public void Refresh(CataloguePage page)
        {
            _page = page;
            Set("disco-fechar-texto", page.Close);
            Set("disco-titulo", page.Title);
            Set("disco-sub", Caps(page.Subtitle));
            Set("disco-moedas", page.Coins);
            Set("disco-unidade", page.CoinsUnit);
            Set("disco-na-lata", Caps(page.InTheTin));
            FillCabinet();
            FillList();
            FillRecord();
            FillCoupon();
            FillReceipt();
            ShowKeys();
        }

        public void Close()
        {
            if (!Shown) return;
            _screen.AddToClassList(HiddenClass);
            _actions = null;
        }

        private void Update()
        {
            // O clique ou a tecla que abriu o catálogo não escolhe nada no mesmo quadro.
            if (!Shown || Time.frameCount == _shownFrame) return;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.anyKey.wasPressedThisFrame) SetPad(false);
                if (KeyboardKey(k) is { } key) _actions?.Press?.Invoke(key);
                else if (k.mKey.wasPressedThisFrame && _page.GalleryButton != null) _actions?.Gallery?.Invoke();
            }
            var pad = Gamepad.current;
            if (pad == null || !Shown) return;
            var button = PadKey(pad);
            var gallery = pad.selectButton.wasPressedThisFrame;
            if (button == null && !gallery) return;
            SetPad(true);
            if (button is { } b) _actions?.Press?.Invoke(b);
            else if (_page.GalleryButton != null) _actions?.Gallery?.Invoke();
        }

        private static CatalogueKey? KeyboardKey(Keyboard k)
        {
            if (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) return CatalogueKey.Back;
            if (k.leftArrowKey.wasPressedThisFrame) return CatalogueKey.Left;
            if (k.rightArrowKey.wasPressedThisFrame) return CatalogueKey.Right;
            if (k.upArrowKey.wasPressedThisFrame) return CatalogueKey.Up;
            if (k.downArrowKey.wasPressedThisFrame) return CatalogueKey.Down;
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) return CatalogueKey.Confirm;
            if (k.spaceKey.wasPressedThisFrame) return CatalogueKey.Play;
            if (k.tabKey.wasPressedThisFrame) return CatalogueKey.SwitchZone;
            if (k.pKey.wasPressedThisFrame) return CatalogueKey.Post;
            return null;
        }

        private static CatalogueKey? PadKey(Gamepad pad)
        {
            if (pad.buttonEast.wasPressedThisFrame) return CatalogueKey.Back;
            if (pad.buttonSouth.wasPressedThisFrame) return CatalogueKey.Confirm;
            if (pad.buttonWest.wasPressedThisFrame) return CatalogueKey.SwitchZone;
            if (pad.buttonNorth.wasPressedThisFrame) return CatalogueKey.Post;
            if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) return CatalogueKey.Left;
            if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) return CatalogueKey.Right;
            if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) return CatalogueKey.Up;
            if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) return CatalogueKey.Down;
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

        // ---------- o gramofone e o gabinete ----------

        private void FillCabinet()
        {
            Set("disco-tocando", _page.NowPlaying);
            _screen.Q("disco-tocando").EnableInClassList("gw-disco__tocando--parado", _page.Stopped);
            _screen.Q("disco-prato").style.backgroundColor = _page.Platter;
            Set("disco-gabinete-cab", Caps(_page.CabinetHeading));
            Set("disco-gabinete-nota", _page.CabinetNote);
            var box = _screen.Q("disco-divisorias");
            box.Clear();
            VisualElement row = null;
            for (var i = 0; i < _page.Slots.Count; i++)
            {
                if (i % SlotsPerRow == 0) row = Add(box, "gw-disco__fila");
                row.Add(NewSlot(_page.Slots[i]));
            }
        }

        private VisualElement NewSlot(CatalogueSlot slot)
        {
            var owned = slot.Kind == RecordSlotKind.Owned;
            var button = NewButton("gw-disco__vaga", () =>
            {
                if (owned) _actions?.Play?.Invoke(slot.RecordId);
            });
            button.EnableInClassList("gw-disco__vaga--tem", owned);
            button.EnableInClassList("gw-disco__vaga--casa", slot.Title != null);
            button.EnableInClassList("gw-disco__vaga--fora", slot.Kind == RecordSlotKind.NotInDemo);
            button.EnableInClassList("gw-disco__vaga--toca", slot.Playing);
            button.EnableInClassList(FocusClass, slot.Focused);
            switch (slot.Kind)
            {
                case RecordSlotKind.Owned:
                    Add(button, "gw-disco__vaga-disco").generateVisualContent += ctx => RecordCatalogueArt.DrawSmallRecord(ctx, slot.Label);
                    break;
                case RecordSlotKind.OnTheWay:
                    Dashed(button, new Color32(226, 184, 102, 255), 2, 6, 4);
                    button.Add(NewLabel(slot.Date, "gw-disco__vaga-data"));
                    break;
                case RecordSlotKind.Vacant:
                    Dashed(button, new Color(241 / 255f, 230 / 255f, 204 / 255f, 0.5f), 2, 6, 4);
                    break;
                default:
                    Dashed(button, new Color(241 / 255f, 230 / 255f, 204 / 255f, 0.16f), 1, 3, 3);
                    break;
            }
            button.Add(NewLabel(slot.Number, "gw-disco__vaga-numero"));
            if (slot.Title != null) button.Add(NewLabel(slot.Title, "gw-disco__vaga-titulo"));
            return button;
        }

        // ---------- a lista ----------

        private void FillList()
        {
            Set("disco-capa-cab", Caps(_page.CoverHeading));
            Set("disco-capa-titulo", _page.CoverTitle);
            Set("disco-capa-linha", _page.CoverLine);
            Set("disco-pagina", _page.PageFoot);
            _screen.Q("disco-pagina-antes").SetEnabled(_page.PageIndex > 0);
            _screen.Q("disco-pagina-depois").SetEnabled(_page.PageIndex < _page.PageCount - 1);
            var rows = _screen.Q("disco-linhas");
            rows.Clear();
            foreach (var data in _page.Rows)
            {
                var row = NewButton("gw-disco__linha", () => _actions?.Select?.Invoke(data.RecordId));
                row.EnableInClassList("gw-disco__linha--on", data.Selected);
                row.EnableInClassList("gw-disco__linha--fora", data.Faded);
                row.EnableInClassList(FocusClass, data.Focused);
                Add(row, "gw-disco__fundo").generateVisualContent += RecordCatalogueArt.DrawRowLine;
                row.Add(NewLabel(data.Number, "gw-disco__linha-numero"));
                Add(row, "gw-disco__linha-disco").generateVisualContent += ctx => RecordCatalogueArt.DrawSmallRecord(ctx, data.Label);
                var names = Add(row, "gw-disco__linha-nomes");
                names.Add(NewLabel(data.Title, "gw-disco__linha-titulo"));
                names.Add(NewLabel(data.Players, "gw-disco__italico"));
                row.Add(data.Stamp != null ? NewStamp(data.Stamp) : NewLabel(data.Price, "gw-disco__linha-preco"));
                rows.Add(row);
            }
        }

        private static VisualElement NewStamp(CatalogueStamp stamp)
        {
            // O nome fica num filho: o tracejado cobriria o texto do próprio elemento.
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.AddToClassList("gw-disco__carimbo");
            box.EnableInClassList("gw-disco__carimbo--cinza", stamp.Ink == CatalogueStampInk.Grey);
            box.EnableInClassList("gw-disco__carimbo--azul", stamp.Ink == CatalogueStampInk.Blue);
            box.EnableInClassList("gw-disco__carimbo--cupom", stamp.Ink == CatalogueStampInk.GreenDashed);
            if (stamp.Ink == CatalogueStampInk.GreenDashed) Dashed(box, new Color32(63, 90, 69, 255), 2.5f, 7, 4);
            box.Add(NewLabel(Caps(stamp.Text), "gw-disco__carimbo-texto"));
            return box;
        }

        private static void Dashed(VisualElement parent, Color color, float width, float dash, float gap) =>
            Add(parent, "gw-disco__fundo").generateVisualContent += ctx => RecordCatalogueArt.DrawDashes(ctx, color, width, dash, gap);

        // ---------- o disco escolhido ----------

        private void FillRecord()
        {
            _screen.Q("disco-grande").MarkDirtyRepaint();
            Set("disco-selo", Caps(_page.RecordLabel));
            Set("disco-nome", _page.RecordTitle);
            Set("disco-formacao", _page.RecordPlayers);
            Set("disco-descricao", _page.RecordDescription);
            Set("disco-capa", _page.RecordCover);
            var stamp = _screen.Q("disco-estado-carimbo");
            stamp.Clear();
            if (_page.RecordStamp != null) stamp.Add(NewStamp(_page.RecordStamp));
            Show(_screen.Q("disco-estado"), _page.RecordStamp != null);
            Set("disco-estado-nota", _page.RecordNote);
            Show(_screen.Q("disco-etiqueta"), _page.TagWhen != null);
            Set("disco-etiqueta-quando", Caps(_page.TagWhen));
            Set("disco-etiqueta-via", _page.TagVia);
            Set("disco-etiqueta-nota", _page.TagNote);
            var note = _screen.Q("disco-anotar");
            Show(note, _page.NoteButton != null);
            note.EnableInClassList(StoppedClass, !_page.NoteEnabled);
            note.EnableInClassList("gw-disco__vazado", _page.NoteCrossesOff);
            Set("disco-anotar-texto", _page.NoteButton);
        }

        // ---------- o cupom e o canhoto ----------

        private void FillCoupon()
        {
            Set("disco-cupom-cab", Caps(_page.CouponHeading));
            Set("disco-cupom-como", _page.CouponHow);
            Set("disco-cupom-vazio", _page.CouponEmpty);
            var lines = _screen.Q("disco-cupom-linhas");
            lines.Clear();
            foreach (var data in _page.Coupon)
            {
                var line = Add(lines, "gw-disco__cupom-linha");
                line.Add(NewLabel(data.Title, "gw-disco__mao"));
                line.Add(NewLabel(data.Price, "gw-disco__cupom-preco"));
                var remove = NewButton("gw-disco__riscar", () => _actions?.CrossOut?.Invoke(data.RecordId));
                remove.generateVisualContent += ctx => GlassCoArt.DrawCross(ctx, new Color32(58, 42, 28, 255));
                line.Add(remove);
            }
            Set("disco-soma", _page.Sum);
            Set("disco-cupom-lata", _page.Tin);
            Set("disco-fica", _page.Stays);
            _screen.Q("disco-fica").EnableInClassList("gw-disco__falta", _page.Short);
            Set("disco-enviar-texto", _page.Send);
            _screen.Q("disco-enviar").EnableInClassList(StoppedClass, !_page.SendEnabled);
            Set("disco-prazo", _page.SendNote);
            _screen.Q("disco-prazo").EnableInClassList("gw-disco__italico", !_page.Short);
            Show(_screen.Q("disco-galeria"), _page.GalleryButton != null);
            Set("disco-galeria-texto", _page.GalleryButton);
        }

        private void FillReceipt()
        {
            Show(_screen.Q("disco-canhoto"), _page.ReceiptStamp != null);
            Set("disco-canhoto-carimbo", Caps(_page.ReceiptStamp));
            Set("disco-canhoto-titulo", _page.ReceiptTitle);
            Set("disco-canhoto-corpo", _page.ReceiptBody);
            Set("disco-canhoto-quando", _page.ReceiptWhen);
            Set("disco-guardar-texto", _page.ReceiptButton);
        }

        private void ShowKeys()
        {
            Set("disco-fechar-tecla", Glyph("B"));
            Set("disco-anotar-tecla", _page.NoteEnabled ? Glyph("A") : null);
            Set("disco-enviar-tecla", _page.SendEnabled ? Glyph("pay") : null);
            Set("disco-galeria-tecla", Glyph("gallery"));
            Set("disco-guardar-tecla", Glyph("A"));
            var hint = _screen.Q("disco-dica");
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
