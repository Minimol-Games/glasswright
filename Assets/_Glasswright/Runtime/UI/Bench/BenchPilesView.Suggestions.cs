using System.Collections.Generic;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Bench;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D08 · o diálogo "Sugerir montes" (HTML: a1, .t06-sugestoes): as seções pela forma e pela cor, uma linha por
    /// grupo com a marca, a amostra, o nome e quantas peças vão para ele; "Cancelar" e "Criar N montes · M peças". O
    /// grupo sob o ponteiro ou com o foco vira a prévia que a mesa contorna em dourado.
    /// </summary>
    public sealed partial class BenchPilesView
    {
        private const string SugRowClass = "t06-sugestoes__linha";

        [Tooltip("O documento do diálogo \"Sugerir montes\", filho deste, acima da barra e do cartão da referência " +
                 "(HTML: z-index 7 contra 4 do .t06-ref).")]
        [SerializeField] private UIDocument _suggestionsDocument;

        private VisualElement _sugRoot, _sugStage, _sugPanel;
        private ScrollView _sugBody;
        private Label _sugTitle, _sugSub, _sugWarn;
        private Button _sugCancel, _sugCreate, _tidy, _suggest;
        private PileSuggestions _suggestions;
        private PileSuggestionGroup _sugPreview;
        private readonly List<(PileSuggestionGroup Group, VisualElement Row, Label Count)> _sugRows =
            new List<(PileSuggestionGroup, VisualElement, Label)>();

        /// <inheritdoc />
        public bool SuggestionsOpen => _suggestions != null;

        /// <inheritdoc />
        public PileSuggestionGroup SuggestionPreview => _suggestions != null ? _sugPreview : null;

        private void BindSuggestions()
        {
            _tidy = _root.Q<Button>("piles-tidy");
            _suggest = _root.Q<Button>("piles-suggest");
            _tidy.clicked += OnTidy;
            _suggest.clicked += OnSuggest;
            _sugRoot = _suggestionsDocument != null ? _suggestionsDocument.rootVisualElement : null;
            if (_sugRoot == null) return;
            _sugStage = _sugRoot.Q("suggest-stage");
            _sugPanel = _sugRoot.Q("piles-suggest-panel");
            _sugBody = _sugRoot.Q<ScrollView>("piles-suggest-body");
            _sugTitle = _sugRoot.Q<Label>("piles-suggest-title");
            _sugSub = _sugRoot.Q<Label>("piles-suggest-sub");
            _sugWarn = _sugRoot.Q<Label>("piles-suggest-warn");
            _sugCancel = _sugRoot.Q<Button>("piles-suggest-cancel");
            _sugCreate = _sugRoot.Q<Button>("piles-suggest-create");
            _sugRoot.RegisterCallback<GeometryChangedEvent>(_ => FitStage(_sugRoot, _sugStage));
            _sugCancel.clicked += CloseSuggestionsByPlayer;
            _sugCreate.clicked += OnCreateSuggested;
        }

        private void UnbindSuggestions()
        {
            _tidy.clicked -= OnTidy;
            _suggest.clicked -= OnSuggest;
            if (_sugCancel == null) return;
            _sugCancel.clicked -= CloseSuggestionsByPlayer;
            _sugCreate.clicked -= OnCreateSuggested;
        }

        // HTML: E, os botões do pé depois de "+ Novo monte": "Arrumar a mesa" (primário) e "Sugerir montes…".
        private void BuildSuggestButtons()
        {
            _tidy.text = Text("bench.piles.tidy");
            _suggest.text = Text("bench.piles.suggest");
            _tidy.EnableInClassList(Hidden, !_panel.CanTidy);
            _suggest.EnableInClassList(Hidden, !_panel.CanSuggest);
        }

        // HTML: U2, o trilho volta à lista e as peças vão para os montes.
        private void OnTidy()
        {
            _openId = null;
            Command?.Invoke(new PileCommand(PileCommandKind.Tidy));
        }

        private void OnSuggest() => Command?.Invoke(new PileCommand(PileCommandKind.Suggest));

        private void OnCreateSuggested()
        {
            if (_suggestions == null || _suggestions.Totals().piles == 0) return;
            _openId = null;
            Command?.Invoke(new PileCommand(PileCommandKind.CreateSuggested));
        }

        // HTML: fechar, pelo Cancelar ou pelo Esc: nada é guardado.
        private void CloseSuggestionsByPlayer() => ShowSuggestions(null);

        /// <inheritdoc />
        public void ShowSuggestions(PileSuggestions suggestions)
        {
            _suggestions = suggestions;
            _sugPreview = null;
            _sugRows.Clear();
            if (_sugPanel == null) return;
            if (suggestions == null)
            {
                _sugPanel.AddToClassList(Hidden);
                _sugBody.Clear();
                return;
            }
            CloseMenu();
            BuildSuggestions();
            _sugPanel.RemoveFromClassList(Hidden);
            // HTML: a1, o foco na primeira marca.
            _sugPanel.schedule.Execute(() =>
            {
                if (_sugRows.Count > 0) _sugRows[0].Row.Focus();
                else _sugCancel.Focus();
            });
        }

        // HTML: a1, o corpo: "forma" e depois "cor", cada grupo numa linha; sem grupos, nadaSugerir.
        private void BuildSuggestions()
        {
            _sugTitle.text = Text("bench.piles.suggest.title");
            _sugSub.text = Text("bench.piles.suggest.sub");
            _sugWarn.text = Text("bench.piles.suggest.glassLater");
            _sugWarn.EnableInClassList(Hidden, !_suggestions.GlassLater);
            _sugCancel.text = Text("bench.piles.suggest.cancel");
            _sugBody.Clear();
            _sugRows.Clear();
            if (_suggestions.Groups.Count == 0)
            {
                var empty = new Label(Text("bench.piles.suggest.nothing")) { pickingMode = PickingMode.Ignore };
                empty.AddToClassList("t06-sugestoes__vazio");
                _sugBody.Add(empty);
            }
            foreach (var section in new[] { PileSuggestionSection.Shape, PileSuggestionSection.Color })
            {
                var any = false;
                foreach (var g in _suggestions.Groups)
                {
                    if (g.Section != section) continue;
                    if (!any)
                    {
                        var key = section == PileSuggestionSection.Shape ? "shape" : "color";
                        var h = new Label(Text($"bench.piles.suggest.{key}").ToUpperInvariant())
                            { pickingMode = PickingMode.Ignore };
                        h.AddToClassList("t06-sugestoes__secao");
                        _sugBody.Add(h);
                        any = true;
                    }
                    _sugBody.Add(SuggestionRow(g));
                }
            }
            RefreshSuggestions();
        }

        private VisualElement SuggestionRow(PileSuggestionGroup g)
        {
            var row = new VisualElement { focusable = true };
            row.AddToClassList(SugRowClass);
            var mark = new Toggle { value = g.Marked, focusable = false };
            mark.AddToClassList("t06-sugestoes__marca");
            mark.RegisterValueChangedCallback(e =>
            {
                g.Marked = e.newValue;
                RefreshSuggestions();
            });
            row.Add(mark);
            var swatch = new VisualElement { pickingMode = PickingMode.Ignore };
            swatch.AddToClassList("t06-sugestoes__amostra");
            Paint(swatch, new PileRow { Swatch = g.Swatch, Pattern = g.Pattern });
            row.Add(swatch);
            row.Add(LabelOf(BaseName(g.Base), "t06-sugestoes__nome"));
            var count = LabelOf("", "t06-sugestoes__n");
            row.Add(count);
            // HTML: a linha inteira é o rótulo da marca; o Enter, o A e o clique a trocam.
            row.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || e.target == mark || mark.Contains(e.target as VisualElement)) return;
                mark.value = !mark.value;
            });
            row.RegisterCallback<NavigationSubmitEvent>(_ => mark.value = !mark.value);
            row.RegisterCallback<PointerEnterEvent>(_ => SetSugPreview(g));
            row.RegisterCallback<PointerLeaveEvent>(_ => { if (_sugPreview == g) SetSugPreview(null); });
            row.RegisterCallback<FocusInEvent>(_ =>
            {
                row.AddToClassList("t06-sugestoes__linha--foco");
                SetSugPreview(g);
            });
            row.RegisterCallback<FocusOutEvent>(_ =>
            {
                row.RemoveFromClassList("t06-sugestoes__linha--foco");
                if (_sugPreview == g) SetSugPreview(null);
            });
            _sugRows.Add((g, row, count));
            return row;
        }

        private void SetSugPreview(PileSuggestionGroup g) => _sugPreview = g;

        // HTML: W9 e o botão Criar, a contagem de cada grupo com as marcas de agora.
        private void RefreshSuggestions()
        {
            foreach (var (g, row, count) in _sugRows)
            {
                var n = _suggestions.Preview(g).Count;
                count.text = n.ToString();
                row.EnableInClassList("t06-sugestoes__linha--vazio", n == 0);
            }
            var (piles, pieces) = _suggestions.Totals();
            _sugCreate.text = piles == 0
                ? Text("bench.piles.suggest.none")
                : Text("bench.piles.suggest.create", piles, pieces);
            _sugCreate.SetEnabled(piles > 0);
        }

        // HTML: lr, o nome da base na língua do jogo, com o número no fim fora de "Monte n", abas e anel.
        private string BaseName(PileBase b)
        {
            var name = b.Kind switch
            {
                PileBaseKind.Number => Text("bench.piles.base.number", b.Number),
                PileBaseKind.Corner => Text("bench.piles.base.corner"),
                PileBaseKind.Border => Text("bench.piles.base.border"),
                PileBaseKind.Lead => Text("bench.piles.base.lead"),
                PileBaseKind.Mixed => Text("bench.piles.base.mixed"),
                PileBaseKind.Detail => Text("bench.piles.base.detail"),
                PileBaseKind.Figure => Text("bench.piles.base.figure"),
                PileBaseKind.Glass => Text("bench.piles.base.glass"),
                PileBaseKind.Tabs => Text($"bench.piles.base.tabs.{System.Math.Clamp(b.Number, 1, 4)}"),
                PileBaseKind.Ring => Text("bench.piles.base.ring", b.Number),
                PileBaseKind.Size => Text($"bench.piles.size.{b.Size}"),
                PileBaseKind.Color => Text($"bench.piles.color.{b.Color}") +
                                      (b.Shade != PileShade.None ? " " + Text($"bench.piles.shade.{ShadeKey(b)}") : ""),
                PileBaseKind.Background => Text("bench.piles.base.background", ShadedOne(b)),
                PileBaseKind.Frame => Text("bench.piles.base.frame", ShadedOne(b)),
                PileBaseKind.Tag => TagName(b) +
                                    (b.Shade != PileShade.None ? " " + Text($"bench.piles.tone.{ShadeKey(b)}") : ""),
                _ => Text("bench.piles.base.number", b.Number),
            };
            var numbered = b.Kind != PileBaseKind.Number && b.Kind != PileBaseKind.Tabs && b.Kind != PileBaseKind.Ring;
            return numbered && b.Number > 0 ? $"{name} {b.Number}" : name;
        }

        private static string ShadeKey(PileBase b) => b.Shade == PileShade.Light ? "light" : "dark";

        // HTML: corMod, a cor no singular com claro/escuro; o inglês põe a cor em minúsculas ("Light blue").
        private string ShadedOne(PileBase b)
        {
            var one = Text($"bench.piles.colorOne.{b.Color}");
            if (b.Shade == PileShade.None) return one;
            if (_table?.LocaleIdentifier.Code == "en") one = one.ToLowerInvariant();
            return Text($"bench.piles.colorShade.{ShadeKey(b)}", one);
        }

        // HTML: lr com tag, o nome da parte do desenho (com a cor quando a mesma parte tem cores diferentes) ou a cor.
        private string TagName(PileBase b)
        {
            var key = $"bench.piles.tag.{b.Tag}";
            if (_table?.GetEntry(key) == null) return Text($"bench.piles.color.{b.Color}");
            var tag = Text(key);
            return b.WithColor
                ? Text("bench.piles.tagColor", tag, Text($"bench.piles.colorOne.{b.Color}").ToLowerInvariant())
                : tag;
        }
    }
}
