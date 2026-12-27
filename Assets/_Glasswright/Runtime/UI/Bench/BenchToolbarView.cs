using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Bench.Tools;
using Glasswright.Core.Options;
using Glasswright.Framework.Bench;
using Glasswright.Framework.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D08 · a barra de ferramentas da mesa (HTML: R1, .t06-ferr): um botão por ferramenta com ícone e rótulo, a dica
    /// com a tecla ao lado (.t06-dica), os botões trancados da loja (gw103_barraExtra), o "? Estojo" e a tabela do
    /// estojo (gw103_estojo), e a faixa "Ver só… / Ver todas" do filtro (.t06-verso). Os textos vêm da tabela UI
    /// (chaves bench.tools.*); as teclas, das ações do input.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchToolbarView : MonoBehaviour, IBenchToolbar, ISuspendable, IKeyLabels
    {
        private const string Hidden = "gw-escondido";
        private const string ButtonClass = "t06-ferr__botao";
        private const string PressedClass = "t06-ferr__botao--apertado";
        private const string PadHoverClass = "t06-ferr__botao--gp";
        private const string LockedClass = "gw103-tranc";
        private const float TipRight = 12, TipDown = 18; // HTML: X1, à direita + 12 e abaixo + 18 do botão
        private const string NewClass = "t06-ferr__botao--nova";
        private const string SeeThroughClass = "ada-tag--transparente";
        private const float NoteRight = 48, NoteUp = 4; // HTML: ftxA_posTag, x = direita + 48, y = topo − 4

        [SerializeField] private UIDocument _document;

        [Tooltip("A tabela UI, com as chaves bench.tools.*.")]
        [SerializeField] private LocalizedStringTable _texts;

        [Tooltip("O cursor do gamepad (implementa IVirtualCursor): o A sobre um botão o aperta.")]
        [SerializeField] private MonoBehaviour _virtualCursor;

        [Header("Teclas mostradas na dica (as ações da mesa)")]
        [SerializeField] private InputActionReference _borderKey;
        [SerializeField] private InputActionReference _leadKey;
        [SerializeField] private InputActionReference _spreadKey;
        [SerializeField] private InputActionReference _gatherKey;
        [SerializeField] private InputActionReference _referenceKey;

        private readonly Dictionary<BenchTool, Button> _buttons = new Dictionary<BenchTool, Button>();
        private readonly List<(Button Button, ToolbarButton Data)> _all = new List<(Button, ToolbarButton)>();
        private IReadOnlyList<ToolbarButton> _shown;
        private IReadOnlyList<KitRow> _kit;
        private StringTable _table;
        private IVirtualCursor _cursor;
        private VisualElement _root, _stage, _bar, _filter, _tip, _kitPanel;
        private ScrollView _kitRows;
        private Label _filterText, _tipText, _tipKey;
        private Button _filterAll, _kitClose, _kitButton;
        private TableFilter _filterShown;
        private bool _padWasPressed;
        private VisualElement _padHover;
        private VisualElement _marks, _selbar;
        private Label _selCount;
        private Button _selNew, _selSpread, _selGather, _selClear;
        private readonly SelectionMarks _drawn = new SelectionMarks();
        private int _countShown = -1;
        private VisualElement _refCorner, _refFrame, _refCard;
        private Label _refFrameText, _refKey, _refText;
        private Button _refLabel;
        private Image _refArt;
        private readonly ReferenceCard _refShown = new ReferenceCard();
        private bool _refTexts;
        private VisualElement _ada, _objectiveRow;
        private Label _adaText, _adaKey, _adaSign, _objective, _float;
        private AdaNote _note;
        private readonly HashSet<BenchTool> _new = new HashSet<BenchTool>();
        private bool _objectiveOn;
        private string _floatKey;
        private float _floatLeft;

        // HTML: .gw-refcanto.clara .qd, borda 2,5 px dashed rgba(58,36,19,,55), raio 5 (a madeira é clara: gwRCcor).
        private static readonly Color RefFrameColor = new Color(58 / 255f, 36 / 255f, 19 / 255f, .55f);
        private const float RefFrameWidth = 2.5f, RefFrameRadius = 5, RefDash = 7.5f;

        // HTML: rgba(111,143,224,,9) nas caixas, ,95 no traço tracejado [8, 6] e rgba(47,79,168,,15) no preenchimento.
        private static readonly Color HintColor = new Color(230 / 255f, 178 / 255f, 76 / 255f, .95f);
        private static readonly Color BoxColor = new Color(111 / 255f, 143 / 255f, 224 / 255f, .9f);
        private static readonly Color MarqueeStroke = new Color(111 / 255f, 143 / 255f, 224 / 255f, .95f);
        private static readonly Color MarqueeFill = new Color(47 / 255f, 79 / 255f, 168 / 255f, .15f);
        private const float Dash = 8, Gap = 6;

        /// <inheritdoc />
        public event Action<BenchTool> ToolClicked;

        /// <inheritdoc />
        public event Action ShowAll;

        /// <inheritdoc />
        public event Action<SelectionCommand> SelectionCommand;

        /// <inheritdoc />
        public bool KitOpen => _kitPanel != null && !_kitPanel.ClassListContains(Hidden);

        /// <summary>A barra está à vista.</summary>
        public bool Shown => _bar != null && !_bar.ClassListContains(Hidden);

        private void Awake()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _cursor = _virtualCursor as IVirtualCursor;
        }

        private void OnEnable()
        {
            _root = _document.rootVisualElement;
            _stage = _root.Q("tools-stage");
            _bar = _root.Q("tools-bar");
            _filter = _root.Q("tools-filter");
            _filterText = _root.Q<Label>("tools-filter-text");
            _filterAll = _root.Q<Button>("tools-filter-all");
            _tip = _root.Q("tools-tip");
            _tipText = _root.Q<Label>("tools-tip-text");
            _tipKey = _root.Q<Label>("tools-tip-key");
            _kitPanel = _root.Q("tools-kit");
            _kitRows = _root.Q<ScrollView>("tools-kit-rows");
            _kitClose = _root.Q<Button>("tools-kit-close");
            _marks = _root.Q("tools-marks");
            _marks.generateVisualContent += DrawMarks;
            _selbar = _root.Q("tools-selbar");
            _selCount = _root.Q<Label>("tools-sel-n");
            _selNew = _root.Q<Button>("tools-sel-new");
            _selSpread = _root.Q<Button>("tools-sel-spread");
            _selGather = _root.Q<Button>("tools-sel-gather");
            _selClear = _root.Q<Button>("tools-sel-clear");
            _selNew.clicked += OnSelNew;
            _selSpread.clicked += OnSelSpread;
            _selGather.clicked += OnSelGather;
            _selClear.clicked += OnSelClear;
            _refCorner = _root.Q("tools-ref-corner");
            _refFrame = _root.Q("tools-ref-frame");
            _refFrame.generateVisualContent += DrawRefFrame;
            _refFrameText = _root.Q<Label>("tools-ref-frame-text");
            _refLabel = _root.Q<Button>("tools-ref-label");
            _refKey = _root.Q<Label>("tools-ref-key");
            _refText = _root.Q<Label>("tools-ref-text");
            _refCard = _root.Q("tools-ref");
            _refArt = _root.Q<Image>("tools-ref-art");
            _refArt.scaleMode = ScaleMode.StretchToFill;
            _refLabel.clicked += OnRefLabel;
            _filterAll.clicked += OnShowAll;
            _kitClose.clicked += CloseKit;
            // HTML: o clique no véu (fora da caixa) fecha.
            _kitPanel.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.target == _kitPanel) CloseKit();
            });
            _ada = _root.Q("tools-ada");
            _adaText = _root.Q<Label>("tools-ada-text");
            _adaKey = _root.Q<Label>("tools-ada-key");
            _adaSign = _root.Q<Label>("tools-ada-sign");
            _objectiveRow = _root.Q("tools-objective-row");
            _objective = _root.Q<Label>("tools-objective");
            _float = _root.Q<Label>("tools-float");
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            _texts.TableChanged += OnTable;
        }

        private void OnDisable()
        {
            if (_filterAll != null) _filterAll.clicked -= OnShowAll;
            if (_selNew != null) _selNew.clicked -= OnSelNew;
            if (_selSpread != null) _selSpread.clicked -= OnSelSpread;
            if (_selGather != null) _selGather.clicked -= OnSelGather;
            if (_selClear != null) _selClear.clicked -= OnSelClear;
            if (_refLabel != null) _refLabel.clicked -= OnRefLabel;
            if (_refFrame != null) _refFrame.generateVisualContent -= DrawRefFrame;
            if (_marks != null) _marks.generateVisualContent -= DrawMarks;
            if (_kitClose != null) _kitClose.clicked -= CloseKit;
            _texts.TableChanged -= OnTable;
        }

        private void OnTable(StringTable table)
        {
            _table = table;
            _countShown = -1;
            _refTexts = false;
            Rebuild();
            RefreshSelection();
            RefreshReference();
            RefreshNote();
            RefreshObjective();
        }

        /// <inheritdoc />
        public void SetAdaNote(AdaNote note)
        {
            if (note == _note) return;
            _note = note;
            RefreshNote();
        }

        /// <inheritdoc />
        public void SetNewTools(IReadOnlyCollection<BenchTool> tools)
        {
            if (tools != null && _new.SetEquals(tools) || tools == null && _new.Count == 0) return;
            _new.Clear();
            if (tools != null) _new.UnionWith(tools);
            RefreshNew();
        }

        /// <inheritdoc />
        public void SetObjective(bool shown)
        {
            if (shown == _objectiveOn) return;
            _objectiveOn = shown;
            RefreshObjective();
        }

        /// <inheritdoc />
        public void Float(string key, Vector2 point, float seconds)
        {
            if (_float == null) return;
            _floatKey = key;
            _floatLeft = seconds;
            _float.style.left = point.x;
            _float.style.top = point.y;
            _float.text = Text(key);
            _float.RemoveFromClassList(Hidden);
        }

        /// <summary>Para os testes: o texto do bilhete da Ada à vista, ou null.</summary>
        public string AdaNoteText => _ada == null || _ada.ClassListContains(Hidden) ? null : _adaText.text;

        /// <summary>Para os testes: a tecla no bilhete da Ada, ou null.</summary>
        public string AdaNoteKey =>
            AdaNoteText == null || _adaKey.ClassListContains(Hidden) ? null : _adaKey.text;

        /// <summary>Para os testes: o objetivo à vista, ou null.</summary>
        public string ObjectiveText =>
            _objectiveRow == null || _objectiveRow.ClassListContains(Hidden) ? null : _objective.text;

        /// <summary>Para os testes: o texto flutuante à vista, ou null.</summary>
        public string FloatText => _float == null || _float.ClassListContains(Hidden) ? null : _float.text;

        /// <summary>Para os testes: o botão está destacado como novo.</summary>
        public bool IsNew(BenchTool tool) => _buttons.TryGetValue(tool, out var b) && b.ClassListContains(NewClass);

        // HTML: ftx_tag(ftx_t("ada." + id), {tecla: ftx_t("tecla", k10)}) e ftxA_posTag.
        private void RefreshNote()
        {
            if (_ada == null) return;
            var on = _note != null && _table != null;
            _ada.EnableInClassList(Hidden, !on);
            if (!on) return;
            _adaText.text = Text($"bench.ada.{_note.Id}");
            _adaSign.text = Text("bench.ada.sign");
            var keys = string.Join(" · ", _note.Keys.Select(KeyOf).Where(k => !string.IsNullOrEmpty(k)));
            _adaKey.text = keys.Length > 0 ? Text("bench.ada.key", keys) : "";
            _adaKey.EnableInClassList(Hidden, keys.Length == 0);
            PlaceNote();
        }

        private void PlaceNote()
        {
            if (_note == null || _ada == null) return;
            var at = _note.Point;
            if (_note.Button is BenchTool tool)
            {
                // HTML: sem o botão na tela, o bilhete fica onde estava.
                if (!_buttons.TryGetValue(tool, out var b) || b.panel == null || float.IsNaN(b.layout.width)) return;
                var r = b.ChangeCoordinatesTo(_stage, new Rect(Vector2.zero, b.layout.size));
                at = new Vector2(r.xMax + NoteRight, r.yMin - NoteUp);
            }
            _ada.style.left = Mathf.Round(at.x);
            _ada.style.top = Mathf.Round(at.y);
        }

        // HTML: a classe nova e o ponto vermelho no canto.
        private void RefreshNew()
        {
            foreach (var kv in _buttons)
            {
                var on = _new.Contains(kv.Key);
                kv.Value.EnableInClassList(NewClass, on);
                var dot = kv.Value.Q(className: "t06-ferr__ponto");
                if (on && dot == null)
                {
                    dot = new VisualElement { pickingMode = PickingMode.Ignore };
                    dot.AddToClassList("t06-ferr__ponto");
                    kv.Value.Add(dot);
                }
                else if (!on) dot?.RemoveFromHierarchy();
            }
        }

        // HTML: X4.textContent = p.t06.objetivo com ftxA-preso.
        private void RefreshObjective()
        {
            if (_objectiveRow == null) return;
            var on = _objectiveOn && _table != null;
            _objectiveRow.EnableInClassList(Hidden, !on);
            if (on) _objective.text = Text("bench.objective");
        }

        private void OnRefLabel() => ToolClicked?.Invoke(BenchTool.Reference);

        /// <inheritdoc />
        public void SetReference(ReferenceCard card)
        {
            var corner = card != null && card.Corner;
            var open = card != null && card.Card && card.Art != null;
            if (corner == _refShown.Corner && open == _refShown.Card && (card?.Frame ?? false) == _refShown.Frame &&
                (card?.Shown ?? false) == _refShown.Shown && (!open || card.Art == _refShown.Art &&
                    card.ArtRect == _refShown.ArtRect))
                return;
            if (corner && (card.Shown != _refShown.Shown)) _refTexts = false;
            _refShown.Corner = corner;
            _refShown.Card = open;
            _refShown.Frame = card?.Frame ?? false;
            _refShown.Shown = card?.Shown ?? false;
            _refShown.Art = open ? card.Art : null;
            _refShown.ArtRect = open ? card.ArtRect : default;
            RefreshReference();
        }

        /// <summary>Para os testes: o texto da legenda da referência à vista, ou null.</summary>
        public string ReferenceText =>
            _refCorner == null || _refCorner.ClassListContains(Hidden) ? null : _refText.text;

        /// <summary>Para os testes: o cartão da referência está à vista.</summary>
        public bool ReferenceCardShown => _refCard != null && !_refCard.ClassListContains(Hidden);

        // HTML: gwRCr (a moldura e a legenda com a tecla) e C5 (o cartão com o desenho no papel #F2E2C2).
        private void RefreshReference()
        {
            if (_refCorner == null) return;
            var corner = _refShown.Corner && _table != null;
            _refCorner.EnableInClassList(Hidden, !corner);
            _refFrame.EnableInClassList(Hidden, !_refShown.Frame);
            _refCard.EnableInClassList(Hidden, !_refShown.Card);
            if (_refShown.Card)
            {
                _refArt.image = _refShown.Art;
                var r = _refShown.ArtRect;
                _refArt.style.left = r.x;
                _refArt.style.top = r.y;
                _refArt.style.width = r.width;
                _refArt.style.height = r.height;
            }
            else _refArt.image = null;
            if (!corner || _refTexts) return;
            _refTexts = true;
            _refFrameText.text = Text("bench.reference.drawing");
            _refText.text = Text(_refShown.Shown ? "bench.reference.hide" : "bench.reference.show");
            _refLabel.tooltip = Text(_refShown.Shown ? "bench.reference.hide.aria" : "bench.reference.show.aria");
            var a = _referenceKey;
            _refKey.text = _keys != null ? _keys.Relabel("Q")
                : a != null && a.action != null ? a.action.GetBindingDisplayString() : "Q";
        }

        // HTML: .gw-refcanto .qd, a borda tracejada; o UI Toolkit não tem borda tracejada, então ela é desenhada.
        private void DrawRefFrame(MeshGenerationContext ctx)
        {
            var r = _refFrame.contentRect;
            if (r.width <= 0) return;
            var p = ctx.painter2D;
            p.strokeColor = RefFrameColor;
            p.lineWidth = RefFrameWidth;
            float h = RefFrameWidth / 2, x0 = h, y0 = h, x1 = r.width - h, y1 = r.height - h, k = RefFrameRadius - h;
            var pts = new List<Vector2>();
            void Arc(Vector2 c, float a0)
            {
                for (var i = 0; i <= 6; i++)
                {
                    var a = (a0 + 90 * i / 6f) * Mathf.Deg2Rad;
                    pts.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * k);
                }
            }
            Arc(new Vector2(x1 - k, y0 + k), -90);
            Arc(new Vector2(x1 - k, y1 - k), 0);
            Arc(new Vector2(x0 + k, y1 - k), 90);
            Arc(new Vector2(x0 + k, y0 + k), 180);
            p.BeginPath();
            var on = true;
            var left = RefDash;
            for (var i = 0; i < pts.Count; i++)
            {
                var a = pts[i];
                var b = pts[(i + 1) % pts.Count];
                var len = Vector2.Distance(a, b);
                var at = 0f;
                if (on) p.MoveTo(a);
                while (len - at > left)
                {
                    at += left;
                    var q = Vector2.Lerp(a, b, at / len);
                    if (on) p.LineTo(q);
                    else p.MoveTo(q);
                    on = !on;
                    left = RefDash;
                }
                left -= len - at;
                if (on) p.LineTo(b);
            }
            p.Stroke();
        }

        private void OnSelNew() => SelectionCommand?.Invoke(Framework.Bench.SelectionCommand.NewPile);

        private void OnSelSpread() => SelectionCommand?.Invoke(Framework.Bench.SelectionCommand.SpreadHere);

        private void OnSelGather() => SelectionCommand?.Invoke(Framework.Bench.SelectionCommand.GatherHere);

        private void OnSelClear() => SelectionCommand?.Invoke(Framework.Bench.SelectionCommand.Clear);

        /// <inheritdoc />
        public void SetSelection(SelectionMarks marks)
        {
            var same = marks == null
                ? _drawn.Count == 0 && _drawn.Boxes.Count == 0 && _drawn.Hints.Count == 0 && _drawn.Lasso.Count == 0 && _drawn.Marquee == null &&
                  !_drawn.ShowBar
                : marks.Count == _drawn.Count && marks.ShowBar == _drawn.ShowBar &&
                  Nullable.Equals(marks.Marquee, _drawn.Marquee) && marks.Boxes.SequenceEqual(_drawn.Boxes) &&
                  marks.Hints.SequenceEqual(_drawn.Hints) &&
                  marks.Lasso.SequenceEqual(_drawn.Lasso);
            if (same) return;
            _drawn.Clear();
            if (marks != null)
            {
                _drawn.Boxes.AddRange(marks.Boxes);
                _drawn.Hints.AddRange(marks.Hints);
                _drawn.Lasso.AddRange(marks.Lasso);
                _drawn.Marquee = marks.Marquee;
                _drawn.Count = marks.Count;
                _drawn.ShowBar = marks.ShowBar;
            }
            _marks?.MarkDirtyRepaint();
            RefreshSelection();
        }

        /// <summary>Para os testes: o texto "N peças" da barra da seleção à vista, ou null.</summary>
        public string SelectionText =>
            _selbar == null || _selbar.ClassListContains(Hidden) ? null : _selCount.text;

        // HTML: as, a barra com "N peças", "Novo monte", "Espalhar aqui", "Juntar aqui" e o ✕.
        private void RefreshSelection()
        {
            if (_selbar == null) return;
            _selbar.EnableInClassList(Hidden, !_drawn.ShowBar || _table == null);
            if (!_drawn.ShowBar || _table == null || _drawn.Count == _countShown) return;
            _countShown = _drawn.Count;
            _selbar.tooltip = Text("bench.selection.title");
            _selCount.text = Text("bench.selection.count", _drawn.Count);
            _selNew.text = Text("bench.selection.newPile");
            _selNew.tooltip = Relabel("N");
            _selSpread.text = Text("bench.selection.spread");
            _selGather.text = Text("bench.selection.gather");
            _selClear.tooltip = Text("bench.selection.clear");
        }

        // HTML: as caixas das selecionadas (2 px), o retângulo e o laço tracejados com preenchimento.
        private void DrawMarks(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            // D08 · HTML: a prévia das sugestões, a caixa das peças do grupo em dourado, 3 px na tela.
            if (_drawn.Hints.Count > 0)
            {
                p.strokeColor = HintColor;
                p.lineWidth = 3;
                foreach (var r in _drawn.Hints)
                {
                    p.BeginPath();
                    p.MoveTo(new Vector2(r.xMin, r.yMin));
                    p.LineTo(new Vector2(r.xMax, r.yMin));
                    p.LineTo(new Vector2(r.xMax, r.yMax));
                    p.LineTo(new Vector2(r.xMin, r.yMax));
                    p.ClosePath();
                    p.Stroke();
                }
            }
            if (_drawn.Boxes.Count > 0)
            {
                p.strokeColor = BoxColor;
                p.lineWidth = 2;
                foreach (var r in _drawn.Boxes)
                {
                    p.BeginPath();
                    p.MoveTo(new Vector2(r.xMin, r.yMin));
                    p.LineTo(new Vector2(r.xMax, r.yMin));
                    p.LineTo(new Vector2(r.xMax, r.yMax));
                    p.LineTo(new Vector2(r.xMin, r.yMax));
                    p.ClosePath();
                    p.Stroke();
                }
            }

            if (_drawn.Marquee is Rect m)
                DrawDashed(p, new[]
                {
                    new Vector2(m.xMin, m.yMin), new Vector2(m.xMax, m.yMin), new Vector2(m.xMax, m.yMax),
                    new Vector2(m.xMin, m.yMax),
                });
            if (_drawn.Lasso.Count > 1) DrawDashed(p, _drawn.Lasso);
        }

        private static void DrawDashed(Painter2D p, IReadOnlyList<Vector2> poly)
        {
            p.fillColor = MarqueeFill;
            p.BeginPath();
            p.MoveTo(poly[0]);
            for (var i = 1; i < poly.Count; i++) p.LineTo(poly[i]);
            p.ClosePath();
            p.Fill();

            // HTML: setLineDash([8, 6]) no contorno fechado.
            p.strokeColor = MarqueeStroke;
            p.lineWidth = 2;
            p.BeginPath();
            var on = true;
            var left = Dash;
            for (var i = 0; i < poly.Count; i++)
            {
                var a = poly[i];
                var b = poly[(i + 1) % poly.Count];
                var len = Vector2.Distance(a, b);
                var at = 0f;
                if (on) p.MoveTo(a);
                while (len - at > left)
                {
                    at += left;
                    var q = Vector2.Lerp(a, b, at / len);
                    if (on) p.LineTo(q);
                    else p.MoveTo(q);
                    on = !on;
                    left = on ? Dash : Gap;
                }
                left -= len - at;
                if (on) p.LineTo(b);
            }
            p.Stroke();
        }

        /// <inheritdoc />
        public void Show(IReadOnlyList<ToolbarButton> buttons, IReadOnlyList<KitRow> kit)
        {
            if (buttons != null && _shown != null && buttons.SequenceEqual(_shown) && kit != null && _kit != null &&
                kit.SequenceEqual(_kit))
                return;
            _shown = buttons;
            _kit = kit;
            Rebuild();
        }

        /// <inheritdoc />
        public void SetState(IReadOnlyCollection<BenchTool> pressed, TableFilter filter)
        {
            foreach (var kv in _buttons) kv.Value.EnableInClassList(PressedClass, pressed.Contains(kv.Key));
            if (filter == _filterShown || _filter == null) return;
            _filterShown = filter;
            RefreshFilter();
        }

        /// <inheritdoc />
        public bool IsOver(Vector2 screenPixel)
        {
            if (_root?.panel == null) return false;
            var refOn = _refShown.Corner || _refShown.Card;
            if (!Shown && !refOn) return false;
            var picked = _root.panel.Pick(ToPanel(screenPixel));
            return picked != null && picked != _root && picked != _stage;
        }

        /// <summary>A pausa ou as Opções estão por cima (A04).</summary>
        public bool Suspended { get; set; }

        private void Update()
        {
            if (_root?.panel == null) return;
            if (_floatKey != null)
            {
                _floatLeft -= Time.unscaledDeltaTime;
                if (_floatLeft <= 0)
                {
                    _floatKey = null;
                    _float.AddToClassList(Hidden);
                }
            }
            if (_note != null)
            {
                PlaceNote();
                // HTML: ftxA_mouseEm, o bilhete fica quase transparente com o ponteiro em cima.
                var m = Mouse.current;
                var over = m != null && _ada.worldBound.Contains(ToPanel(m.position.ReadValue()));
                _ada.EnableInClassList(SeeThroughClass, over);
            }
            if (KitOpen && !Suspended && (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                            Gamepad.current?.buttonEast.wasPressedThisFrame == true))
                CloseKit();

            // HTML: o cursor do gamepad passa por cima (gp-hover) e o A aperta o botão sob ele.
            var visible = _cursor != null && _cursor.Visible;
            var under = visible ? ButtonAt(_cursor.ScreenPixel) : null;
            if (under != _padHover)
            {
                _padHover?.RemoveFromClassList(PadHoverClass);
                _padHover?.RemoveFromClassList("gw103-estojo__fechar--gp");
                _padHover = under;
                _padHover?.AddToClassList(KitOpen ? "gw103-estojo__fechar--gp" : PadHoverClass);
                if (under != null && !KitOpen && under.ClassListContains(ButtonClass)) ShowTip(under);
                else if (!KitOpen && visible) HideTip();
            }

            var pressed = visible && _cursor.Pressed;
            if (pressed && !_padWasPressed && under != null)
                using (var e = NavigationSubmitEvent.GetPooled())
                {
                    e.target = under;
                    under.SendEvent(e);
                }
            _padWasPressed = pressed;
        }

        // O botão da barra (ou o Fechar do estojo aberto) sob o pixel da janela.
        private VisualElement ButtonAt(Vector2 pixel)
        {
            var picked = _root.panel.Pick(ToPanel(pixel));
            for (var e = picked; e != null && e != _root; e = e.parent)
                if (KitOpen ? e == _kitClose : e.ClassListContains(ButtonClass) || e.ClassListContains("t06-selbar__btn") ||
                                               e == _refLabel)
                    return e;
            return null;
        }

        private void Rebuild()
        {
            if (_bar == null || _table == null) return;
            _bar.Clear();
            _buttons.Clear();
            _all.Clear();
            _padHover = null;
            HideTip();
            var show = _shown != null;
            _bar.EnableInClassList(Hidden, !show);
            if (!show)
            {
                CloseKit();
                _filter.AddToClassList(Hidden);
                return;
            }

            foreach (var data in _shown)
            {
                var b = ToolButton(data.Tool, Text($"bench.tools.{Key(data.Tool)}"));
                if (data.Locked)
                {
                    b.AddToClassList(LockedClass);
                    b.clicked += () => ShowTip(b);
                }
                else
                {
                    var tool = data.Tool;
                    b.clicked += () => ToolClicked?.Invoke(tool);
                    _buttons[tool] = b;
                }
                _all.Add((b, data));
                _bar.Add(b);
            }

            // HTML: gw103_botaoAjuda, o "?" sempre por último.
            _kitButton = new Button { name = "tools-kit-button" };
            _kitButton.AddToClassList(ButtonClass);
            _kitButton.AddToClassList("gw103-ajuda");
            var mark = new Label("?") { pickingMode = PickingMode.Ignore };
            mark.AddToClassList("gw103-ajuda__marca");
            _kitButton.Add(mark);
            _kitButton.Add(LabelOf(Text("bench.tools.kit"), "t06-ferr__rotulo"));
            _kitButton.clicked += OpenKit;
            Hover(_kitButton);
            _bar.Add(_kitButton);

            _kitPanel.Q<Label>("tools-kit-title").text = Text("bench.tools.kit.title");
            _kitPanel.Q<Label>("tools-kit-sub").text = Text("bench.tools.kit.sub");
            _kitClose.text = Text("bench.tools.kit.close");
            FillKit();
            _filterShown = (TableFilter)(-1);
            RefreshNew();
        }

        private Button ToolButton(BenchTool tool, string label)
        {
            var b = new Button { name = $"tools-{Key(tool)}" };
            b.AddToClassList(ButtonClass);
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("t06-ferr__icone");
            icon.AddToClassList($"t06-ferr__icone--{tool}");
            b.Add(icon);
            b.Add(LabelOf(label, "t06-ferr__rotulo"));
            Hover(b);
            return b;
        }

        private void Hover(Button b)
        {
            b.RegisterCallback<PointerEnterEvent>(_ => ShowTip(b));
            b.RegisterCallback<PointerLeaveEvent>(_ => HideTip());
            b.RegisterCallback<FocusInEvent>(_ => ShowTip(b));
            b.RegisterCallback<FocusOutEvent>(_ => HideTip());
        }

        // HTML: X1, a dica à direita do botão, com a tecla; nas trancadas, a loja.
        private void ShowTip(VisualElement b)
        {
            if (b == null) return;
            string text, key = null;
            if (b == _kitButton) text = Text("bench.tools.kit.tip");
            else
            {
                var data = _all.FirstOrDefault(x => x.Button == b).Data;
                if (data.Locked)
                {
                    var name = Text($"bench.tools.store.{StoreId(data.Tool)}");
                    text = data.Status == ToolStoreStatus.Arriving
                        ? Text("bench.tools.locked.arriving", name)
                        : Text("bench.tools.locked.price", name, data.Price);
                }
                else
                {
                    text = Text($"bench.tools.{Key(data.Tool)}.tip");
                    key = KeyOf(data.Tool);
                }
            }

            _tipText.text = text;
            _tipKey.text = key ?? "";
            _tipKey.EnableInClassList(Hidden, string.IsNullOrEmpty(key));
            var r = b.ChangeCoordinatesTo(_stage, new Rect(Vector2.zero, b.layout.size));
            _tip.style.left = r.xMax + TipRight;
            _tip.style.top = r.yMin + TipDown;
            _tip.RemoveFromClassList(Hidden);
        }

        private void HideTip() => _tip?.AddToClassList(Hidden);

        private void RefreshFilter()
        {
            var on = _filterShown == TableFilter.Border || _filterShown == TableFilter.Corners ||
                     _filterShown == TableFilter.Lead;
            _filter.EnableInClassList(Hidden, !on || !Shown);
            if (!on || _table == null) return;
            _filterText.text = Text(_filterShown switch
            {
                TableFilter.Border => "bench.tools.only.border",
                TableFilter.Corners => "bench.tools.only.corners",
                _ => "bench.tools.only.lead",
            });
            _filterAll.text = Text("bench.tools.only.all");
        }

        private void OnShowAll() => ShowAll?.Invoke();

        private void OpenKit()
        {
            if (_kitPanel == null) return;
            if (KitOpen)
            {
                CloseKit();
                return;
            }
            HideTip();
            _kitPanel.RemoveFromClassList(Hidden);
            _kitClose.Focus();
        }

        private void CloseKit() => _kitPanel?.AddToClassList(Hidden);

        private ShortcutLabels _keys;

        /// <inheritdoc />
        public void SetKeyLabels(ShortcutLabels labels)
        {
            _keys = labels;
            _refTexts = false;
            _countShown = -1;
            if (_table == null) return;
            RefreshNote();
            FillKit();
        }

        private string Relabel(string key) => _keys != null ? _keys.Relabel(key) : key;

        // HTML: gw103_estojo, uma linha por ficha: nome e tecla, o que faz, de onde vem.
        private void FillKit()
        {
            _kitRows.Clear();
            if (_kit == null) return;
            foreach (var row in _kit)
            {
                var line = new VisualElement { name = $"tools-kit-{row.Id}" };
                line.AddToClassList("gw103-estojo__linha");
                if (row.InStore) line.AddToClassList("gw103-estojo__linha--loja");

                var name = new VisualElement();
                name.AddToClassList("gw103-estojo__nome");
                name.Add(LabelOf(Text($"bench.tools.kit.{row.Id}.name"), "gw103-estojo__nome-texto"));
                var keyText = Relabel(Text($"bench.tools.kit.{row.Id}.key"));
                if (keyText != "—") name.Add(LabelOf(keyText, "gw103-estojo__kbd"));
                line.Add(name);

                var does = Text($"bench.tools.kit.{row.Id}.does");
                if (row.Id == "F01") does += " " + Text("bench.tools.kit.corners");
                var faz = new VisualElement();
                faz.AddToClassList("gw103-estojo__faz");
                faz.Add(LabelOf(does, null));
                line.Add(faz);

                var from = new VisualElement();
                from.AddToClassList("gw103-estojo__de");
                from.Add(LabelOf(row.FromKit ? Text("bench.tools.kit.from.ada")
                    : row.Status == ToolStoreStatus.Owned ? Text("bench.tools.kit.from.yours")
                    : row.Status == ToolStoreStatus.Arriving ? Text("bench.tools.kit.from.tomorrow")
                    : Text("bench.tools.kit.from.price", row.Price), null));
                line.Add(from);
                _kitRows.Add(line);
            }
        }

        /// <summary>Para os testes: o texto da dica à vista, ou null.</summary>
        public string TipText => _tip == null || _tip.ClassListContains(Hidden) ? null : _tipText.text;

        /// <summary>Para os testes: o texto da faixa do filtro à vista, ou null.</summary>
        public string FilterText => _filter == null || _filter.ClassListContains(Hidden) ? null : _filterText.text;

        /// <summary>Para os testes: o elemento pelo nome.</summary>
        public VisualElement Element(string name) => _root?.Q(name);

        private static Label LabelOf(string text, string cls)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            if (cls != null) l.AddToClassList(cls);
            return l;
        }

        private string Text(string key, params object[] args)
        {
            var entry = _table?.GetEntry(key);
            if (entry == null) return key;
            return args.Length == 0 ? entry.GetLocalizedString() : entry.GetLocalizedString(args);
        }

        private string KeyOf(BenchTool tool)
        {
            var a = tool switch
            {
                BenchTool.Border => _borderKey,
                BenchTool.Lead => _leadKey,
                BenchTool.Spread => _spreadKey,
                BenchTool.Gather => _gatherKey,
                BenchTool.Reference => _referenceKey,
                _ => null,
            };
            return a != null && a.action != null ? a.action.GetBindingDisplayString() : null;
        }

        private static string Key(BenchTool tool) => tool switch
        {
            BenchTool.Border => "border",
            BenchTool.Reference => "reference",
            BenchTool.Spread => "spread",
            BenchTool.Gather => "gather",
            BenchTool.Lead => "lead",
            BenchTool.Piles => "piles",
            BenchTool.Locator => "locator",
            BenchTool.Magnifier => "magnifier",
            _ => "cloth",
        };

        private static string StoreId(BenchTool tool) =>
            tool == BenchTool.Locator ? BenchToolbar.LocatorId : BenchToolbar.MagnifierId;

        // A tela de 1920 × 1080 no centro do painel, na maior escala que cabe (como a mesa).
        private void Fit()
        {
            var size = _root.layout.size;
            if (size.x <= 0 || size.y <= 0) return;
            var s = Mathf.Min(size.x / 1920f, size.y / 1080f);
            _stage.style.scale = new Scale(new Vector3(s, s, 1));
            _stage.style.left = (size.x - 1920 * s) / 2;
            _stage.style.top = (size.y - 1080 * s) / 2;
        }

        private Vector2 ToPanel(Vector2 pixel) =>
            RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(pixel.x, Screen.height - pixel.y));

        private void OnValidate()
        {
            if (_virtualCursor != null && !(_virtualCursor is IVirtualCursor)) _virtualCursor = null;
        }
    }
}
