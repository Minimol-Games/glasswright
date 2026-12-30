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
    /// E03 · o registro da estante: a estante com uma baia por família e a prancheta com o que há, o que vem e o que a
    /// encomenda pede. A tela só mostra a <see cref="RackPage"/> e repassa os toques: setas escolhem a família, G (X) vai à
    /// Glass Co., M (View) mostra a pasta de Bath e Esc (B) volta. HTML: SCR.est.
    /// </summary>
    public sealed class RackLedgerView : MonoBehaviour
    {
        private const string HiddenClass = "gw-est--oculto";

        [SerializeField] private UIDocument _document;

        [Tooltip("Os glifos das teclas: B, g e gallery (HTML: KEY).")]
        [SerializeField] private HudKeyGlyph[] _glyphs = new HudKeyGlyph[0];

        private VisualElement _screen;
        private ScrollView _sheet;
        private RackPage _page;
        private RackActions _actions;
        private bool _pad;
        private PadFamily _padFamily;
        private int _shownFrame = -1;

        /// <summary>As folhas da família no catálogo do Sr. Hale, pelo índice.</summary>
        public static IReadOnlyList<int> SheetsOf(string family) => RackLedgerArt.Sheets(family);

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        /// <summary>O que está na tela (testes).</summary>
        internal RackPage Page => _page;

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
            _screen = root.Q("est-tela");
            _sheet = root.Q<ScrollView>("est-folha");
            root.Q<Button>("est-fechar").clicked += () => _actions?.Leave?.Invoke();
            root.Q<Button>("est-loja").clicked += () => _actions?.Shop?.Invoke();
            root.Q<Button>("est-galeria").clicked += () => _actions?.Gallery?.Invoke();
            _screen.generateVisualContent += PaperDesk.Draw;
            _sheet.generateVisualContent += PaperSheet.DrawLoose;
            // HTML: o box-shadow de .clipb, .paper, .clipb:before e .note.
            PaperShadow.Under(root.Q(className: "gw-est__prancheta"), new Vector2(0, 16), 34, 0.5f);
            PaperShadow.Under(_sheet, new Vector2(0, 14), 30, 0.45f);
            PaperShadow.On(_sheet, root.Q("est-clipe"), new Vector2(0, 3), 6, 0.4f);
            PaperShadow.Under(root.Q("est-bilhete"), new Vector2(0, 6), 12, 0.35f);
            root.Q("est-movel").generateVisualContent += RackLedgerArt.DrawShelf;
            root.Q("est-clipe").generateVisualContent += RackLedgerArt.DrawClip;
            root.Q("est-tracejado").generateVisualContent +=
                ctx => RecordCatalogueArt.DrawDashes(ctx, new Color32(140, 115, 80, 255), 1.5f, 5, 4);
        }

        /// <summary>Abre o registro.</summary>
        public void Show(RackPage page, bool pad, RackActions actions)
        {
            if (_screen == null) OnEnable();
            _actions = actions;
            _pad = pad;
            _shownFrame = Time.frameCount;
            _screen.RemoveFromClassList(HiddenClass);
            Refresh(page);
        }

        /// <summary>Redesenha tudo (HTML: draw).</summary>
        public void Refresh(RackPage page)
        {
            PaperScroll.ToTop(_sheet);
            _page = page;
            Set("est-fechar-texto", page.Close);
            Set("est-titulo", page.Title);
            Set("est-sub", Caps(page.Subtitle));
            Set("est-moedas", page.Coins);
            Set("est-unidade", page.CoinsUnit);
            Set("est-na-lata", Caps(page.InTheTin));
            Set("est-movel-nota", page.ShelfNote);
            FillShelf();
            FillTable();
            FillCatalogue();
            FillFoot();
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
            // O clique ou a tecla que abriu o registro não escolhe nada no mesmo quadro.
            if (!Shown || Time.frameCount == _shownFrame) return;
            PaperScroll.Drive(_sheet);
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.anyKey.wasPressedThisFrame) SetPad(false);
                if (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) _actions?.Leave?.Invoke();
                else if (k.downArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame) _actions?.Move?.Invoke(1);
                else if (k.upArrowKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame) _actions?.Move?.Invoke(-1);
                else if (k.gKey.wasPressedThisFrame) GoToTheShop();
                else if (k.mKey.wasPressedThisFrame) ShowTheFolder();
            }
            var pad = Gamepad.current;
            if (pad == null || !Shown) return;
            var next = pad.dpad.down.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame
                || pad.leftStick.down.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame;
            var previous = pad.dpad.up.wasPressedThisFrame || pad.dpad.left.wasPressedThisFrame
                || pad.leftStick.up.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame;
            if (next || previous || pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame
                || pad.selectButton.wasPressedThisFrame) SetPad(true);
            if (pad.buttonEast.wasPressedThisFrame) _actions?.Leave?.Invoke();
            else if (next) _actions?.Move?.Invoke(1);
            else if (previous) _actions?.Move?.Invoke(-1);
            else if (pad.buttonWest.wasPressedThisFrame) GoToTheShop();
            else if (pad.selectButton.wasPressedThisFrame) ShowTheFolder();
        }

        // HTML: sem Glass Co. ainda, a tecla G não faz nada.
        private void GoToTheShop()
        {
            if (_page.ShopButton != null) _actions?.Shop?.Invoke();
        }

        private void ShowTheFolder()
        {
            if (_page.NoteButton != null) _actions?.Gallery?.Invoke();
        }

        private void SetPad(bool pad)
        {
            var family = PadButtons.Family;
            if (_pad == pad && _padFamily == family) return;
            _pad = pad;
            _padFamily = family;
            ShowKeys();
        }

        private void FillShelf()
        {
            var bays = _screen.Q("est-baias");
            bays.Clear();
            for (var i = 0; i < _page.Rows.Count; i++)
            {
                var row = _page.Rows[i];
                var bay = NewButton("gw-est__baia", () => _actions?.Select?.Invoke(row.Family));
                bay.style.left = RackLedgerArt.BayLeft(i);
                bay.EnableInClassList("gw-est__baia--on", row.Selected);
                Add(bay, "gw-est__folhas").generateVisualContent += ctx => RackLedgerArt.DrawBay(ctx, row);
                if (row.Empty != null) bay.Add(NewLabel(row.Empty, "gw-est__vazio"));
                if (row.TagTitle != null)
                {
                    var tag = Add(bay, "gw-est__etiqueta");
                    tag.style.left = RackLedgerArt.TagLeft(row);
                    Add(tag, "gw-est__etiqueta-furo");
                    tag.Add(NewLabel(Caps(row.TagTitle), "gw-est__etiqueta-titulo"));
                    tag.Add(NewLabel(row.TagText, "gw-est__etiqueta-texto"));
                }
                bay.Add(NewLabel(Caps(row.Name), "gw-est__placa"));
                bays.Add(bay);
            }
        }

        private void FillTable()
        {
            Set("est-cab", Caps(_page.Heading));
            Set("est-folha-titulo", _page.SheetTitle);
            Set("est-ada", _page.AdaNote);
            Set("est-col-familia", Caps(_page.ColumnFamily));
            Set("est-col-estante", Caps(_page.ColumnStock));
            Set("est-col-caminho", Caps(_page.ColumnComing));
            Set("est-col-pede", Caps(_page.ColumnNeed));
            var rows = _screen.Q("est-linhas");
            rows.Clear();
            foreach (var data in _page.Rows)
            {
                var row = NewButton("gw-est__linha", () => _actions?.Select?.Invoke(data.Family));
                row.EnableInClassList("gw-est__linha--on", data.Selected);

                var family = Add(row, "gw-est__familia");
                var chip = NewGlass("gw-est__ficha", RackLedgerArt.ChipColor(data.Family), 0);
                family.Add(chip);
                family.Add(NewLabel(data.Name, "gw-est__familia-nome"));

                var stock = Add(row, "gw-est__estoque");
                var count = Add(stock, "gw-est__contagem");
                count.Add(NewLabel(data.Stock, "gw-est__quanto"));
                AddMarks(Add(count, "gw-est__riscos"), data.Sheets);
                if (data.Used != null || data.MoreMarks != null)
                {
                    var under = Add(stock, "gw-est__contagem");
                    if (data.MoreMarks != null) under.Add(NewLabel(data.MoreMarks, "gw-est__mais"));
                    if (data.Used != null) under.Add(NewLabel(data.Used, "gw-est__lapis"));
                }

                var coming = Add(row, "gw-est__caminho");
                coming.Add(NewLabel(data.Coming, "gw-est__lapis"));
                if (data.ComingWhere != null) coming.Add(NewLabel(data.ComingWhere, "gw-est__lapis"));

                var need = Add(row, "gw-est__pede");
                need.Add(NewLabel(data.Need, data.State == RackNeed.None ? "gw-est__nada" : "gw-est__pede-quanto"));
                if (data.NeedNote != null)
                    need.Add(NewLabel(data.NeedNote, data.State == RackNeed.Missing ? "gw-est__falta" : "gw-est__ha"));
                rows.Add(row);
            }
        }

        private static void AddMarks(VisualElement box, int sheets)
        {
            var marks = Mathf.Min(sheets, RackLedger.MaxMarks);
            for (var left = marks; left > 0; left -= RackLedgerArt.MarksPerGroup)
            {
                var count = Mathf.Min(left, RackLedgerArt.MarksPerGroup);
                Add(box, "gw-est__grupo").generateVisualContent += ctx => RackLedgerArt.DrawMarks(ctx, count);
            }
        }

        private void FillCatalogue()
        {
            Set("est-catalogo-cab", Caps(_page.CatalogueHeading));
            var sheets = _screen.Q("est-catalogo-folhas");
            sheets.Clear();
            foreach (var sheet in _page.Catalogue)
            {
                var item = Add(sheets, "gw-est__amostra");
                item.Add(NewGlass("gw-est__amostra-vidro", GlassSheetArt.ColorOf(sheet.Key), sheet.Key));
                item.Add(NewLabel(sheet.Value, "gw-est__amostra-nome"));
            }
        }

        private void FillFoot()
        {
            Set("est-encomenda-cab", Caps(_page.OrderHeading));
            Set("est-veredito", _page.Verdict);
            var verdict = _screen.Q("est-veredito");
            verdict.EnableInClassList("gw-est__falta", _page.VerdictKind == RackVerdict.Missing);
            verdict.EnableInClassList("gw-est__ha", _page.VerdictKind == RackVerdict.OnTheWay || _page.VerdictKind == RackVerdict.Enough);
            Set("est-chegou", _page.Arrived);
            Show(_screen.Q("est-loja"), _page.ShopButton != null);
            Set("est-loja-texto", _page.ShopButton);
            Set("est-rodape", _page.FootNote);
            Set("est-retalhos", _page.Offcuts);
            Show(_screen.Q("est-bilhete"), _page.NoteButton != null);
            Set("est-bilhete-titulo", _page.NoteTitle);
            Set("est-bilhete-texto", _page.NoteText);
            Set("est-galeria-texto", _page.NoteButton);
        }

        private void ShowKeys()
        {
            Set("est-fechar-tecla", Glyph("B"));
            Set("est-loja-tecla", Glyph("g"));
            Set("est-galeria-tecla", Glyph("gallery"));
            var hint = _screen.Q("est-dica");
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

        private static VisualElement NewGlass(string className, Color color, int texture)
        {
            var glass = new VisualElement { pickingMode = PickingMode.Ignore };
            glass.AddToClassList(className);
            glass.style.backgroundColor = color;
            var art = Add(glass, "gw-est__vidro");
            art.generateVisualContent += ctx => GlassSheetArt.Draw(ctx, texture);
            return glass;
        }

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
            label.AddToClassList("gw-est__texto");
            return label;
        }

        // As teclas trazem as margens do Notebook.uss, que o gw-est__texto zeraria.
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
