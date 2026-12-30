using System.Globalization;
using Glasswright.Core.Bench.Cutting;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Framework.Bench;
using Glasswright.Framework.Input;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D02 · a tela da mesa de corte por cima da bancada (HTML: gw10_mesaCorte, .gw10-corte, z-index 9000): cobre a
    /// janela com o palco de 1920 × 1080 escalado para caber (fundo #1E140E), anda o relógio da
    /// <see cref="CuttingTable"/>, mostra os textos (Localization, tabela UI) e leva o input:
    /// <list type="bullet">
    /// <item>mouse: as cores, as folhas da estante, "A casa corta" e o botão principal (HTML: bts);</item>
    /// <item>teclado: 1, 2, 3 escolhem a folha, setas para cima e para baixo a cor, para os lados a folha, Enter e
    /// Espaço riscam ou levam (HTML: tec);</item>
    /// <item>gamepad: o direcional como as setas e o A como o Enter.</item>
    /// </list>
    /// O desenho é do <see cref="CuttingTableCanvas"/>. O aparecer (,35 s) e o sumir (,45 s) são a opacidade do palco.
    /// </summary>
    public sealed class CuttingTableView : MonoBehaviour, ICuttingScreen, ISuspendable
    {
        private const string HiddenClass = "gw10-escondido";
        private const string FamilyCurrentClass = "gw10-cor--vez";
        private const string FamilyHoverClass = "gw10-cor--hover";
        private const string FamilyDoneClass = "gw10-cor--feita";
        private const string SheetNameChosenClass = "gw10-folha__nome--escolhida";
        private const string PileFullClass = "gw10-monte__nome--cheio";
        private const string ScoreClass = "gw10-botao--riscar";
        private const string TakeClass = "gw10-botao--levar";
        private const int MaxFamilies = 6;
        private const int SwatchSize = 54; // HTML: textura(x, …, 54, 54)

        [SerializeField] private UIDocument _document;

        [Header("Textos (tabela UI)")]
        [SerializeField] private LocalizedString _title;
        [SerializeField] private LocalizedString _subtitle;
        [SerializeField] private LocalizedString _subtitleClient;
        [SerializeField] private LocalizedString _house;
        [SerializeField] private LocalizedString _houseNote;
        [SerializeField] private LocalizedString _familiesTitle;
        [Tooltip("Os nomes das cores, na ordem do ColorFamily (vermelhos, amarelos, verdes, azuis, roxos, claros).")]
        [SerializeField] private LocalizedString[] _familyNames = new LocalizedString[6];
        [SerializeField] private LocalizedString _familyPatterns;
        [SerializeField] private LocalizedString _familyPreCut;
        [SerializeField] private LocalizedString _familyCut;
        [SerializeField] private LocalizedString _sheetNote;
        [SerializeField] private LocalizedString _preCut;
        [SerializeField] private LocalizedString _usage;
        [SerializeField] private LocalizedString _usageText;
        [SerializeField] private LocalizedString _doneTitle;
        [SerializeField] private LocalizedString _doneText;
        [SerializeField] private LocalizedString _rack;
        [Tooltip("Os nomes das folhas: catedral, opalescente, martelado.")]
        [SerializeField] private LocalizedString[] _sheetNames = new LocalizedString[3];
        [SerializeField] private LocalizedString[] _sheetPhrases = new LocalizedString[3];
        [SerializeField] private LocalizedString _ada;
        [SerializeField] private LocalizedString _keys;
        [SerializeField] private LocalizedString _score;
        [SerializeField] private LocalizedString _scoring;
        [SerializeField] private LocalizedString _breaking;
        [SerializeField] private LocalizedString _take;

        private VisualElement _root;
        private VisualElement _stage;
        private CuttingTableCanvas _canvas;
        private Button _houseButton;
        private Button _mainButton;
        private readonly VisualElement[] _families = new VisualElement[MaxFamilies];
        private readonly Label[] _pileLabels = new Label[MaxFamilies];
        private readonly VisualElement[] _sheets = new VisualElement[3];
        private readonly Label[] _sheetNameLabels = new Label[3];
        private CuttingArt _art;
        private ICuttingSheets _glass;
        private string _orderTitle;
        private int _hoverFamily = -1;

        /// <inheritdoc />
        public CuttingTable Table { get; private set; }

        /// <summary>O texto de um elemento da tela (para os testes); null escondido.</summary>
        internal string TextOf(string name)
        {
            var e = _root?.Q(name);
            for (var a = e; a != null; a = a.parent)
                if (a.ClassListContains(HiddenClass)) return null;
            return e is TextElement t ? t.text : null;
        }

        /// <summary>A tela cobre a janela (para os testes).</summary>
        internal bool Shown => _root != null && _root.resolvedStyle.display == DisplayStyle.Flex;

        /// <summary>Um elemento da tela pelo nome (para os testes acharem o lugar dele na janela).</summary>
        internal VisualElement Element(string name) => _root?.Q(name);

        /// <inheritdoc />
        public void Open(CuttingTable table, CuttingArt art, string title, ICuttingSheets sheets = null)
        {
            Table = table;
            _glass = sheets;
            _art = art;
            _orderTitle = title;
            if (_canvas != null)
            {
                _canvas.Table = table;
                _canvas.Art = art;
                _canvas.Sheets = sheets;
            }
            if (_root != null) _root.style.display = DisplayStyle.Flex;
            Refresh();
        }

        /// <inheritdoc />
        public void Close()
        {
            Table = null;
            _glass = null;
            if (_canvas != null)
            {
                _canvas.Table = null;
                _canvas.Sheets = null;
            }
            // As folhas são da bancada, que as solta: nada aqui continua a apontar para elas.
            foreach (var row in _families)
                if (row != null) row.ElementAt(0).style.backgroundImage = StyleKeyword.None;
            if (_root != null) _root.style.display = DisplayStyle.None;
        }

        private void OnEnable()
        {
            _root = _document != null ? _document.rootVisualElement?.Q("cut-root") : null;
            if (_root == null) return;
            _stage = _root.Q("cut-stage");
            _canvas = _root.Q<CuttingTableCanvas>("cut-canvas");
            _houseButton = _root.Q<Button>("cut-house");
            _mainButton = _root.Q<Button>("cut-main");
            _houseButton.clicked += OnHouse;
            _mainButton.clicked += OnMain;
            for (var j = 0; j < MaxFamilies; j++)
            {
                var index = j;
                _families[j] = _root.Q($"cut-family-{j}");
                _families[j].RegisterCallback<PointerDownEvent>(_ => OnFamily(index));
                _families[j].RegisterCallback<PointerEnterEvent>(_ => _hoverFamily = index);
                _families[j].RegisterCallback<PointerLeaveEvent>(_ => { if (_hoverFamily == index) _hoverFamily = -1; });
                _root.Q($"cut-family-{j}-check").generateVisualContent += DrawCheck;
                _pileLabels[j] = _root.Q<Label>($"cut-pile-{j}");
            }
            for (var j = 0; j < 3; j++)
            {
                var index = j;
                _sheets[j] = _root.Q($"cut-sheet-{j}");
                _sheets[j].RegisterCallback<PointerDownEvent>(_ => Table?.Choose(index));
                _sheets[j].RegisterCallback<PointerEnterEvent>(_ => SetHoverSheet(index));
                _sheets[j].RegisterCallback<PointerLeaveEvent>(_ => { if (_canvas.HoverSheet == index) SetHoverSheet(-1); });
                _sheetNameLabels[j] = _root.Q<Label>($"cut-sheet-{j}-name");
            }
            var usage = _root.Q<Label>("cut-usage-text");
            usage.RegisterCallback<GeometryChangedEvent>(_ => FitUsage(usage));
            // HTML: o wheel da tela não passa para a bancada.
            _root.RegisterCallback<WheelEvent>(e => e.StopPropagation());
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            if (Table == null) _root.style.display = DisplayStyle.None;
            else Open(Table, _art, _orderTitle, _glass);
        }

        private void OnDisable()
        {
            if (_houseButton != null) _houseButton.clicked -= OnHouse;
            if (_mainButton != null) _mainButton.clicked -= OnMain;
        }

        // HTML: o visto, #F3EAD8 de 3 px.
        private static void DrawCheck(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.strokeColor = new Color32(0xF3, 0xEA, 0xD8, 255);
            p.lineWidth = 3;
            p.BeginPath();
            p.MoveTo(new Vector2(6, 13));
            p.LineTo(new Vector2(11, 19));
            p.LineTo(new Vector2(21, 7));
            p.Stroke();
        }

        private void OnHouse() => Table?.HouseCut();

        private void OnMain() => Table?.Confirm();

        private void OnFamily(int index) => Table?.Select(index);

        private void SetHoverSheet(int index)
        {
            if (_canvas != null) _canvas.HoverSheet = index;
        }

        /// <summary>A pausa ou as Opções estão por cima (A04).</summary>
        public bool Suspended { get; set; }

        private void Update()
        {
            var table = Table;
            if (table == null || _root == null) return;
            if (!Suspended) ReadKeys(table);
            table.Update(Time.unscaledDeltaTime);
            if (table.Closed)
            {
                Close();
                return;
            }
            Refresh();
        }

        // HTML: tec (teclado), com o gamepad no lugar das setas e do Enter.
        private static void ReadKeys(CuttingTable table)
        {
            var k = Keyboard.current;
            var pad = Gamepad.current;
            if (k != null)
            {
                if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) table.Choose(0);
                if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) table.Choose(1);
                if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) table.Choose(2);
            }
            if (Pressed(k?.enterKey, k?.numpadEnterKey, k?.spaceKey, pad?.buttonSouth)) table.Confirm();
            if (Pressed(k?.downArrowKey, pad?.dpad.down)) table.Step(1);
            if (Pressed(k?.upArrowKey, pad?.dpad.up)) table.Step(-1);
            if (Pressed(k?.rightArrowKey, pad?.dpad.right)) table.Cycle(1);
            if (Pressed(k?.leftArrowKey, pad?.dpad.left)) table.Cycle(-1);
        }

        private static bool Pressed(params UnityEngine.InputSystem.Controls.ButtonControl[] keys)
        {
            foreach (var key in keys)
                if (key != null && key.wasPressedThisFrame) return true;
            return false;
        }

        // HTML: ajustar, o palco escalado para caber e centrado.
        private void Fit()
        {
            var size = _root.layout.size;
            if (size.x <= 0 || size.y <= 0) return;
            var s = Mathf.Min(size.x / 1920f, size.y / 1080f);
            _stage.style.scale = new Scale(new Vector3(s, s, 1));
            _stage.style.left = (size.x - 1920 * s) / 2;
            _stage.style.top = (size.y - 1080 * s) / 2;
        }

        // HTML: desenhar, a parte dos textos e botões.
        private void Refresh()
        {
            var table = Table;
            if (table == null || _root == null) return;
            var culture = Culture();
            var done = table.Phase == CuttingPhase.Done;
            var family = table.Family;
            var layout = table.Layout(family);

            _stage.style.opacity = (float)(table.Closing is { } c ? 1 - c : table.Opening);
            SetText("cut-title", _title.GetLocalizedString());
            SetText("cut-subtitle", table.FromClient > 0
                ? _subtitleClient.GetLocalizedString(_orderTitle, table.FromClient)
                : _subtitle.GetLocalizedString(_orderTitle));
            _houseButton.text = _house.GetLocalizedString();
            _houseButton.SetEnabled(table.CanHouseCut);
            SetText("cut-house-note", _houseNote.GetLocalizedString());
            SetText("cut-families-title", _familiesTitle.GetLocalizedString());

            for (var j = 0; j < MaxFamilies; j++)
            {
                var row = _families[j];
                var shown = j < table.Families.Count;
                row.EnableInClassList(HiddenClass, !shown);
                _pileLabels[j].EnableInClassList(HiddenClass, !shown);
                if (!shown) continue;
                var f = table.Families[j];
                var fl = table.Layout(f);
                var current = j == table.Current && !done;
                row.EnableInClassList(FamilyCurrentClass, current);
                row.EnableInClassList(FamilyHoverClass, !current && _hoverFamily == j);
                row.EnableInClassList(FamilyDoneClass, table.IsDone(f));
                var swatch = row.Q("cut-family-" + j + "-swatch");
                swatch.style.backgroundColor = CuttingTableCanvas.SheetColor(_art, f, table.Chosen(f));
                if (_glass?.Sheet(f, table.Chosen(f), SwatchSize, SwatchSize) is RenderTexture glass)
                    swatch.style.backgroundImage = Background.FromRenderTexture(glass);
                var name = _familyNames[(int)f].GetLocalizedString();
                row.Q<Label>("cut-family-" + j + "-name").text = name;
                row.Q<Label>("cut-family-" + j + "-line").text = table.IsDone(f)
                    ? _familyCut.GetLocalizedString(fl.Total,
                        _sheetNames[table.Chosen(f)].GetLocalizedString().ToLower(culture))
                    : _familyPatterns.GetLocalizedString(fl.Total) +
                      (fl.PreCut > 0 ? _familyPreCut.GetLocalizedString(fl.PreCut) : "");
                // HTML: os montes, "nome · n".
                var pile = table.Pile(f);
                var center = CuttingTable.PileCenter(j, table.Families.Count);
                var label = _pileLabels[j];
                label.text = pile > 0 ? name + " · " + pile : name;
                label.style.left = (float)(center.x - 100);
                label.EnableInClassList(PileFullClass, pile > 0);
            }
            // A cor do último texto da lista fica no fillStyle do HTML e pinta os buracos dos moldes que caíram.
            _canvas.HoleColor = table.Current == table.Families.Count - 1 && !done
                ? new Color(43 / 255f, 30 / 255f, 22 / 255f, .7f)
                : new Color(243 / 255f, 234 / 255f, 216 / 255f, .6f);

            Show("cut-sheet-note", !done && table.Phase == CuttingPhase.Choose, _sheetNote.GetLocalizedString());
            Show("cut-precut", !done && layout.PreCut > 0, () => _preCut.GetLocalizedString(layout.PreCut));
            Show("cut-usage-label", !done, _usage.GetLocalizedString());
            Show("cut-usage-text", !done,
                () => _usageText.GetLocalizedString((int)math.floor(layout.Usage * 100 + .5)));
            Show("cut-done-title", done, _doneTitle.GetLocalizedString());
            Show("cut-done-text", done, () => _doneText.GetLocalizedString());
            Show("cut-rack-title", true, _rack.GetLocalizedString());
            for (var j = 0; j < 3; j++)
            {
                _sheets[j].EnableInClassList(HiddenClass, done);
                _sheets[j].pickingMode = table.CanChoose ? PickingMode.Position : PickingMode.Ignore;
                var nameLabel = _sheetNameLabels[j];
                nameLabel.EnableInClassList(HiddenClass, done);
                nameLabel.text = _sheetNames[j].GetLocalizedString();
                nameLabel.EnableInClassList(SheetNameChosenClass, table.Chosen(family) == j);
            }
            Show("cut-sheet-phrase", !done, () => _sheetPhrases[table.Chosen(family)].GetLocalizedString());
            Show("cut-ada", !done, () => _ada.GetLocalizedString());
            Show("cut-keys", !done, () => _keys.GetLocalizedString());

            _mainButton.EnableInClassList(ScoreClass, !done);
            _mainButton.EnableInClassList(TakeClass, done);
            _mainButton.text = done ? _take.GetLocalizedString()
                : table.Phase == CuttingPhase.Choose ? _score.GetLocalizedString()
                : table.Phase == CuttingPhase.Scoring ? _scoring.GetLocalizedString()
                : _breaking.GetLocalizedString();
            _mainButton.SetEnabled(done ? !table.Finished : table.CanChoose);
            _canvas.ButtonShadows.Clear();
            foreach (var button in new[] { _houseButton, _mainButton })
                if (button.enabledSelf && button.layout.width > 0) _canvas.ButtonShadows.Add(button.layout);
            _canvas.MarkDirtyRepaint();
        }

        /// <summary>A folha de vidro na amostra de uma cor (para os testes); null com a cor lisa.</summary>
        internal RenderTexture SwatchOf(int family) =>
            _root?.Q("cut-family-" + family + "-swatch").style.backgroundImage.value.renderTexture;

        private void SetText(string name, string text) => _root.Q<Label>(name).text = text;

        private void FitUsage(Label usage)
        {
            if (usage.layout.width <= 0) return;
            _canvas.UsageBar = CuttingTableCanvas.UsageBarFor(usage.layout.width);
            usage.style.left = _canvas.UsageTextLeft;
            _canvas.MarkDirtyRepaint();
        }

        private void Show(string name, bool shown, string text) => Show(name, shown, () => text);

        private void Show(string name, bool shown, System.Func<string> text)
        {
            var label = _root.Q<Label>(name);
            label.EnableInClassList(HiddenClass, !shown);
            if (shown) label.text = text();
        }

        private static CultureInfo Culture()
        {
            var code = LocalizationSettings.SelectedLocale?.Identifier.Code;
            try
            {
                return code != null ? CultureInfo.GetCultureInfo(code) : CultureInfo.InvariantCulture;
            }
            catch (CultureNotFoundException)
            {
                return CultureInfo.InvariantCulture;
            }
        }
    }
}
