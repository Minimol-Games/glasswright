using System;
using System.Collections.Generic;
using Glasswright.Core.Bench.Table;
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
    /// D08 · o trilho de montes da mesa (HTML: dr, .t06-band.t06-trilho): a lista dos montes com a amostra, o nome e a
    /// contagem; o monte aberto com a grade das peças em páginas; o menu do monte; o renomear; o arrasto de um monte
    /// sobre outro; a prévia da peça sob o ponteiro (desenharLupa). Os textos vêm da tabela UI (chaves
    /// bench.piles.*). A bancada diz o que mostrar (<see cref="Show"/>) e recebe os pedidos (<see cref="Command"/>).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class BenchPilesView : MonoBehaviour, IBenchPiles, ISuspendable
    {
        private const string Hidden = "gw-escondido";
        private const string RowClass = "t06-trilho__linha";
        private const string CellClass = "t06-trilho__cel";
        private const string PadHoverClass = "t06-trilho__btn--gp";
        private const float DoubleClick = .26f; // HTML: _ com setTimeout de 260 ms
        private const float DragStart = 8; // HTML: c2, 8 px lógicos
        private const float GridScale = 2.2f, PreviewScale = 3.2f; // HTML: e4 e w5, a escala máxima da peça
        private const float PreviewSize = 236, PreviewInset = 30; // HTML: w5, b2 = 236 e a peça em b2 − 30

        // HTML: aa, os desenhos das amostras (repeating-linear-gradient etc.), com o preto da amostra.
        private static readonly Color PatternDark = new Color(0, 0, 0, .34f);

        [SerializeField] private UIDocument _document;

        [Tooltip("A tabela UI, com as chaves bench.piles.*.")]
        [SerializeField] private LocalizedStringTable _texts;

        [Tooltip("O cursor do gamepad (implementa IVirtualCursor): o A sobre um monte o abre, sobre uma peça a pega.")]
        [SerializeField] private MonoBehaviour _virtualCursor;

        private IVirtualCursor _cursor;
        private StringTable _table;
        private VisualElement _root, _stage, _band, _list, _open, _openHead, _openSwatch, _actions, _grid, _arrows;
        private VisualElement _ghost, _ghostSwatch, _menu, _preview;
        private ScrollView _rows;
        private Label _title, _total, _hint, _openName, _openCount, _openMat, _gridEmpty, _page, _ghostName;
        private Button _new, _returnAll, _undo, _back, _menuButton, _return, _spread, _up, _down;
        private Button _mat, _matFocus, _matTidy, _matGather, _matStore;
        private VisualElement _matActions;
        private PilesPanel _known;
        private bool _keepOpen;

        // HTML: .tap e .com-tapete, a borda 1 px tracejada rgba(255,240,214,.45); as linhas com a borda de 1,5 px.
        private static readonly Color TapEdge = new Color(1, 240 / 255f, 214 / 255f, .45f);
        private static readonly Color RowEdge = new Color(226 / 255f, 196 / 255f, 146 / 255f, .16f);
        private static readonly Color RowEdgeHot = new Color(230 / 255f, 178 / 255f, 76 / 255f, .55f);
        private Image _previewArt;

        private PilesPanel _panel;
        private int _shownHash;
        private int _rowsShown;
        private string _openId;
        private int _pageRow;
        private readonly Dictionary<string, VisualElement> _rowById = new Dictionary<string, VisualElement>();
        private readonly List<Cell> _cells = new List<Cell>();
        private Cell _hover;
        private string _menuId;
        private string _renaming;
        private TextField _renameField;
        private bool _renameDone;
        private (string Id, float Time) _lastClick;
        private RowDrag _drag;
        private VisualElement _markedElement;
        private VisualElement _padHover;
        private bool _padWasPressed;

        private sealed class Cell
        {
            public VisualElement Element;
            public Image Art;
            public int Piece;
            public int Index;
            public bool HasArt;
        }

        private sealed class RowDrag
        {
            public string Id;
            public VisualElement Row;
            public Vector2 From;
            public int Pointer;
            public bool Moved;
            public string Target;
        }

        /// <inheritdoc />
        public event Action<PileCommand> Command;

        /// <inheritdoc />
        public event Action<int, Vector2, bool> PieceTaken;

        /// <inheritdoc />
        public bool Visible => _band != null && !_band.ClassListContains(Hidden);

        /// <inheritdoc />
        public bool Busy => _menuId != null || _renaming != null || _suggestions != null;

        /// <summary>O monte aberto no trilho (HTML: aberto); null na lista.</summary>
        public string OpenPile => _openId;

        /// <summary>Um elemento do trilho pelo nome (para os testes).</summary>
        public VisualElement Element(string name) => _root?.Q(name) ?? _sugRoot?.Q(name);

        private void Awake()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _cursor = _virtualCursor as IVirtualCursor;
        }

        private void OnEnable()
        {
            _root = _document.rootVisualElement;
            _stage = _root.Q("piles-stage");
            _band = _root.Q("piles-band");
            _list = _root.Q("piles-list");
            _open = _root.Q("piles-open");
            _title = _root.Q<Label>("piles-title");
            _total = _root.Q<Label>("piles-total");
            _rows = _root.Q<ScrollView>("piles-rows");
            _new = _root.Q<Button>("piles-new");
            _returnAll = _root.Q<Button>("piles-return-all");
            _undo = _root.Q<Button>("piles-undo");
            _hint = _root.Q<Label>("piles-hint");
            _openHead = _root.Q("piles-open-head");
            _back = _root.Q<Button>("piles-back");
            _openName = _root.Q<Label>("piles-open-name");
            _menuButton = _root.Q<Button>("piles-menu");
            _openSwatch = _root.Q("piles-open-swatch");
            _openCount = _root.Q<Label>("piles-open-count");
            _openMat = _root.Q<Label>("piles-open-mat");
            _mat = _root.Q<Button>("piles-mat");
            _matActions = _root.Q("piles-mat-actions");
            _matFocus = _root.Q<Button>("piles-mat-focus");
            _matTidy = _root.Q<Button>("piles-mat-tidy");
            _matGather = _root.Q<Button>("piles-mat-gather");
            _matStore = _root.Q<Button>("piles-mat-store");
            Tap(_openMat);
            _actions = _root.Q("piles-actions");
            _return = _root.Q<Button>("piles-return");
            _spread = _root.Q<Button>("piles-spread");
            _grid = _root.Q("piles-grid");
            _gridEmpty = _root.Q<Label>("piles-grid-empty");
            _arrows = _root.Q("piles-arrows");
            _up = _root.Q<Button>("piles-up");
            _down = _root.Q<Button>("piles-down");
            _page = _root.Q<Label>("piles-page");
            _ghost = _root.Q("piles-ghost");
            _ghostSwatch = _root.Q("piles-ghost-swatch");
            _ghostName = _root.Q<Label>("piles-ghost-name");
            _menu = _root.Q("piles-menu-panel");
            _preview = _root.Q("piles-preview");
            _previewArt = _root.Q<Image>("piles-preview-art");
            _previewArt.scaleMode = ScaleMode.StretchToFill;
            _back.text = "";
            _back.generateVisualContent += DrawBack;

            BindSuggestions();
            _new.clicked += OnNew;
            _returnAll.clicked += OnReturnAll;
            _undo.clicked += OnUndo;
            _back.clicked += CloseOpen;
            _menuButton.clicked += OnMenuButton;
            _return.clicked += OnReturn;
            _spread.clicked += OnSpread;
            _mat.clicked += OnMat;
            _matFocus.clicked += OnMatFocus;
            _matTidy.clicked += OnMatTidy;
            _matGather.clicked += OnMatGather;
            _matStore.clicked += OnMatStore;
            _up.clicked += OnUp;
            _down.clicked += OnDown;
            _openName.RegisterCallback<PointerDownEvent>(OnOpenNameDown);
            _openHead.RegisterCallback<ContextClickEvent>(OnOpenHeadContext);
            _grid.RegisterCallback<WheelEvent>(OnGridWheel);
            _grid.RegisterCallback<GeometryChangedEvent>(_ => BuildGrid());
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            _root.RegisterCallback<PointerDownEvent>(OnRootDown, TrickleDown.TrickleDown);
            _texts.TableChanged += OnTable;
        }

        private void OnDisable()
        {
            if (_new == null) return;
            UnbindSuggestions();
            _new.clicked -= OnNew;
            _returnAll.clicked -= OnReturnAll;
            _undo.clicked -= OnUndo;
            _back.clicked -= CloseOpen;
            _back.generateVisualContent -= DrawBack;
            _menuButton.clicked -= OnMenuButton;
            _return.clicked -= OnReturn;
            _spread.clicked -= OnSpread;
            _mat.clicked -= OnMat;
            _matFocus.clicked -= OnMatFocus;
            _matTidy.clicked -= OnMatTidy;
            _matGather.clicked -= OnMatGather;
            _matStore.clicked -= OnMatStore;
            _up.clicked -= OnUp;
            _down.clicked -= OnDown;
            _texts.TableChanged -= OnTable;
        }

        private void OnTable(StringTable table)
        {
            _table = table;
            _shownHash = 0;
            Rebuild();
        }

        /// <inheritdoc />
        public void Show(PilesPanel panel)
        {
            if (panel == null)
            {
                if (_panel == null && !Visible) return;
                _panel = null;
                _shownHash = 0;
                _rowsShown = 0;
                CloseMenu();
                CancelRename();
                EndDrag();
                ShowSuggestions(null);
                _hover = null;
                _band?.AddToClassList(Hidden);
                _preview?.AddToClassList(Hidden);
                return;
            }

            _panel = panel;
            // HTML: p3 e U2, um monte novo volta o trilho à lista.
            if (panel.Rows.Count > _rowsShown && !_keepOpen) _openId = null;
            _keepOpen = false;
            _rowsShown = panel.Rows.Count;
            var hash = Hash(panel);
            if (hash == _shownHash && Visible) return;
            _shownHash = hash;
            if (_renaming != null) return; // HTML: r2 só remonta ao terminar
            Rebuild();
        }

        /// <inheritdoc />
        public void Remember(PilesPanel panel) => _known = panel;

        // O que muda o trilho: os montes, os nomes, as cores, as peças, os tapetes e a luz da mesa.
        private static int Hash(PilesPanel panel)
        {
            unchecked
            {
                var h = 17 + panel.Stored * 31 + (panel.Lit ? 7 : 0) + (panel.CanSuggest ? 3 : 0) +
                        (panel.CanTidy ? 11 : 0) + (panel.CanUndo ? 13 : 0);
                foreach (var r in panel.Rows)
                {
                    h = h * 31 + r.Id.GetHashCode();
                    h = h * 31 + (r.Name?.GetHashCode() ?? 0);
                    h = h * 31 + (r.Swatch?.GetHashCode() ?? 0);
                    h = h * 31 + r.Base.GetHashCode();
                    foreach (var p in r.Pieces) h = h * 31 + p;
                    h = h * 31 + r.Pieces.Count;
                    h = h * 31 + (r.HasMat ? 1 + r.OnMat : 0);
                }
                return h == 0 ? 1 : h;
            }
        }

        /// <inheritdoc />
        public bool IsOver(Vector2 screenPixel)
        {
            if (_root?.panel == null || !Visible) return false;
            var picked = _root.panel.Pick(ToPanel(screenPixel));
            return picked != null && picked != _root && picked != _stage;
        }

        /// <inheritdoc />
        public PileDropTarget TargetAt(Vector2 screenPixel)
        {
            if (_root?.panel == null || !Visible || _panel == null) return PileDropTarget.None;
            var at = ToStage(screenPixel);
            // HTML: O1, com um monte aberto, a grade e o cabeçalho guardam nele; o resto do trilho devolve.
            if (_openId != null)
            {
                if (Contains(_grid, at) || Contains(_openHead, at)) return new PileDropTarget(PileDropKind.Pile, _openId);
                return Contains(_band, at) ? new PileDropTarget(PileDropKind.Rail) : PileDropTarget.None;
            }
            foreach (var kv in _rowById)
                if (Contains(kv.Value, at))
                    return new PileDropTarget(PileDropKind.Pile, kv.Key);
            if (Contains(_new, at)) return new PileDropTarget(PileDropKind.New);
            return Contains(_band, at) ? new PileDropTarget(PileDropKind.Rail) : PileDropTarget.None;
        }

        /// <inheritdoc />
        public void MarkTarget(PileDropTarget target)
        {
            VisualElement element = null;
            if (target.Kind == PileDropKind.New) element = _new;
            else if (target.Kind == PileDropKind.Pile)
                element = _openId != null ? _grid : _rowById.TryGetValue(target.PileId ?? "", out var row) ? row : null;
            if (element == _markedElement) return;
            _markedElement?.RemoveFromClassList(AlvoClass(_markedElement));
            _markedElement = element;
            _markedElement?.AddToClassList(AlvoClass(_markedElement));
        }

        private string AlvoClass(VisualElement e) => e == _new ? "t06-trilho__btn--alvo" :
            e == _grid ? "t06-trilho__janela--alvo" : "t06-trilho__linha--alvo";

        // HTML: E, remonta o trilho: a lista ou o monte aberto.
        private void Rebuild()
        {
            if (_band == null || _table == null) return;
            CloseMenu();
            _markedElement = null;
            _rowById.Clear();
            if (_panel == null)
            {
                _band.AddToClassList(Hidden);
                return;
            }
            _band.RemoveFromClassList(Hidden);
            if (_openId != null && Row(_openId) == null) _openId = null;
            _list.EnableInClassList(Hidden, _openId != null);
            _open.EnableInClassList(Hidden, _openId == null);
            if (_openId == null) BuildList();
            else BuildOpen();
        }

        // HTML: w, a lista.
        private void BuildList()
        {
            _cells.Clear();
            _hover = null;
            _preview.AddToClassList(Hidden);
            _title.text = Text("bench.piles.title").ToUpperInvariant();
            _total.text = _panel.Stored > 0 ? Text("bench.piles.stored", _panel.Stored) : "";
            _rows.Clear();
            if (_panel.Rows.Count == 0)
                _rows.Add(LabelOf(Text("bench.piles.empty"), "t06-trilho__vazio"));
            foreach (var r in _panel.Rows)
            {
                var row = new VisualElement { focusable = true, name = $"pile-{r.Id}" };
                row.AddToClassList(RowClass);
                // HTML: vazio só sem peças e sem tapete; com tapete, a borda tracejada e a contagem no tapete.
                if (r.Pieces.Count == 0 && !r.HasMat) row.AddToClassList("t06-trilho__linha--vazio");
                row.Add(Swatch(r));
                var name = LabelOf(NameOf(r.Id), "t06-trilho__nome");
                row.Add(name);
                if (r.HasMat)
                {
                    row.AddToClassList("t06-trilho__linha--tapete");
                    var hot = new[] { false };
                    row.RegisterCallback<PointerEnterEvent>(_ => { hot[0] = true; row.MarkDirtyRepaint(); });
                    row.RegisterCallback<PointerLeaveEvent>(_ => { hot[0] = false; row.MarkDirtyRepaint(); });
                    row.RegisterCallback<FocusInEvent>(_ => { hot[0] = true; row.MarkDirtyRepaint(); });
                    row.RegisterCallback<FocusOutEvent>(_ => { hot[0] = false; row.MarkDirtyRepaint(); });
                    row.generateVisualContent += ctx =>
                    {
                        var l = ctx.visualElement.layout;
                        var p = ctx.painter2D;
                        var on = hot[0] || row.ClassListContains("t06-trilho__linha--gp");
                        p.strokeColor = on ? RowEdgeHot : RowEdge;
                        p.lineWidth = 1.5f;
                        Dashes.RoundRect(p, new Rect(.75f, .75f, l.width - 1.5f, l.height - 1.5f), 10, 6, 4);
                    };
                    var tap = LabelOf(r.OnMat.ToString(), "t06-tap");
                    Tap(tap);
                    row.Add(tap);
                }
                if (r.Pieces.Count > 0 || !r.HasMat)
                {
                    var n = LabelOf(r.Pieces.Count.ToString(), "t06-trilho__n");
                    if (r.Pieces.Count == 0) n.AddToClassList("t06-trilho__n--zero");
                    row.Add(n);
                }
                var id = r.Id;
                row.RegisterCallback<PointerDownEvent>(e => OnRowDown(e, id, row));
                row.RegisterCallback<PointerMoveEvent>(OnRowMove);
                row.RegisterCallback<PointerUpEvent>(OnRowUp);
                row.RegisterCallback<PointerCaptureOutEvent>(_ => EndDrag());
                row.RegisterCallback<ContextClickEvent>(_ => OpenMenu(id, row));
                row.RegisterCallback<NavigationSubmitEvent>(_ => Open(id));
                row.RegisterCallback<KeyDownEvent>(e => OnRowKey(e, id, row));
                _rowById[id] = row;
                _rows.Add(row);
            }
            _new.text = Text("bench.piles.new");
            _returnAll.text = Text("bench.piles.returnAll");
            _returnAll.EnableInClassList(Hidden, _panel.Stored == 0);
            // D11 · HTML: a.podeDesfazer && Y(T.desfazer, {variante: "link", icone: "girar"}), depois do devolver.
            _undo.text = Text("bench.piles.undo");
            _undo.EnableInClassList(Hidden, !_panel.CanUndo);
            _hint.text = Text("bench.piles.hint");
            BuildSuggestButtons();
        }

        // HTML: B, o monte aberto.
        private void BuildOpen()
        {
            var r = Row(_openId);
            _openName.text = NameOf(r.Id);
            _openName.tooltip = Text("bench.piles.renameHint");
            _back.tooltip = Text("bench.piles.back");
            _menuButton.tooltip = Text("bench.piles.menu");
            _openSwatch.Clear();
            Paint(_openSwatch, r);
            _openCount.text = Text("bench.piles.pieces", r.Pieces.Count);
            _openMat.text = r.HasMat ? Text("bench.piles.mat.on", r.OnMat) : "";
            _openMat.EnableInClassList(Hidden, !r.HasMat);
            _return.text = Text("bench.piles.return");
            _spread.text = Text("bench.piles.spreadHere");
            _return.SetEnabled(r.Pieces.Count > 0);
            _spread.SetEnabled(r.Pieces.Count > 0);
            // HTML: B, as ações com peças guardadas ou sem tapete; "Estender num tapete" ou "Pôr no tapete".
            _actions.EnableInClassList(Hidden, r.Pieces.Count == 0 && r.HasMat);
            _mat.text = Text(r.HasMat ? "bench.piles.mat.add" : "bench.piles.mat.extend");
            _mat.SetEnabled(r.Pieces.Count > 0);
            // HTML: acoes-tapete, Ver o tapete, Arrumar, Recolher e Guardar no trilho.
            _matActions.EnableInClassList(Hidden, !r.HasMat);
            _matFocus.text = Text("bench.piles.mat.focus");
            _matTidy.text = Text("bench.piles.mat.tidy");
            _matGather.text = Text("bench.piles.mat.gather");
            _matStore.text = Text("bench.piles.mat.store");
            _matTidy.SetEnabled(r.OnMat > 0);
            _matGather.SetEnabled(r.OnMat > 0);
            _up.tooltip = Text("bench.piles.up");
            _down.tooltip = Text("bench.piles.down");
            _gridEmpty.text = Text(r.HasMat ? "bench.piles.mat.onlyOnMat" : "bench.piles.pileEmpty");
            _gridEmpty.EnableInClassList(Hidden, r.Pieces.Count > 0);
            BuildGrid();
        }

        // HTML: k e P, a grade de 2 colunas em páginas de linhas: cel = floor((largura − 4) / 2).
        private void BuildGrid()
        {
            foreach (var c in _cells) c.Element.RemoveFromHierarchy();
            _cells.Clear();
            _hover = null;
            if (_openId == null || _panel == null) return;
            var r = Row(_openId);
            if (r == null) return;
            var g = Geometry();
            if (g.Cell <= 0) return;
            var maxPage = Math.Max(0, (r.Pieces.Count + 1) / 2 - g.Rows);
            _pageRow = Mathf.Clamp(_pageRow, 0, maxPage);
            var first = _pageRow * 2;
            for (var i = first; i < Math.Min(r.Pieces.Count, first + 2 * g.Rows); i++)
            {
                var k = i - first;
                var e = new VisualElement { focusable = true, name = $"pile-cell-{i}" };
                e.AddToClassList(CellClass);
                e.style.left = k % 2 * g.Cell + 2;
                e.style.top = k / 2 * g.Cell;
                e.style.width = g.Cell - 4;
                e.style.height = g.Cell - 4;
                var art = new Image { pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.StretchToFill };
                art.AddToClassList("t06-trilho__peca");
                e.Add(art);
                var cell = new Cell { Element = e, Art = art, Piece = r.Pieces[i], Index = i };
                PlaceArt(cell, g.Cell - 4, g.Cell - 4 - 12, GridScale);
                e.RegisterCallback<PointerDownEvent>(ev => OnCellDown(ev, cell));
                e.RegisterCallback<PointerEnterEvent>(_ => SetHover(cell));
                e.RegisterCallback<PointerLeaveEvent>(_ =>
                {
                    if (_hover == cell) SetHover(null);
                });
                e.RegisterCallback<FocusInEvent>(_ => SetHover(cell));
                e.RegisterCallback<FocusOutEvent>(_ =>
                {
                    if (_hover == cell) SetHover(null);
                });
                e.RegisterCallback<NavigationSubmitEvent>(_ =>
                    Command?.Invoke(new PileCommand(PileCommandKind.ReturnPiece, _openId, cell.Piece.ToString())));
                _grid.Add(e);
                _cells.Add(cell);
            }
            _arrows.EnableInClassList(Hidden, maxPage == 0);
            _page.text = r.Pieces.Count > 0
                ? $"{first + 1}–{Math.Min(r.Pieces.Count, first + 2 * g.Rows)} / {r.Pieces.Count}"
                : "";
            _up.SetEnabled(_pageRow > 0);
            _down.SetEnabled(_pageRow < maxPage);
        }

        private (float Cell, int Rows) Geometry()
        {
            var w = _grid.contentRect.width;
            var h = _grid.contentRect.height;
            if (float.IsNaN(w) || w <= 0 || h <= 0) return (0, 0);
            var cell = Mathf.Floor((w - 4) / 2);
            return (cell, Math.Max(1, Mathf.FloorToInt(h / cell)));
        }

        // HTML: z5, a peça no centro, escala min(max, caixa / maior lado), girada e espelhada no verso.
        private void PlaceArt(Cell cell, float box, float inner, float maxScale)
        {
            var thumb = _panel?.Thumb?.Invoke(cell.Piece) ?? default;
            cell.HasArt = thumb.Texture != null;
            Place(cell.Art, thumb, box, inner, maxScale);
        }

        private static void Place(Image art, PieceThumb thumb, float box, float inner, float maxScale)
        {
            if (thumb.Texture == null || thumb.Size.x <= 0 || thumb.Size.y <= 0)
            {
                art.image = null;
                return;
            }
            var k = Mathf.Min(maxScale, inner / Mathf.Max(thumb.Size.x, thumb.Size.y));
            float w = thumb.Size.x * k, h = thumb.Size.y * k;
            art.image = thumb.Texture;
            art.uv = thumb.Uv;
            art.style.width = w;
            art.style.height = h;
            art.style.left = (box - w) / 2;
            art.style.top = (box - h) / 2;
            art.style.rotate = new Rotate(90 * thumb.Rotation);
            art.style.scale = new Scale(new Vector3(thumb.Back ? -1 : 1, 1, 1));
        }

        // HTML: w5, a peça sob o ponteiro em 236 × 236 à esquerda do trilho, centrada na célula.
        private void SetHover(Cell cell)
        {
            _hover = cell;
            if (cell == null || _panel == null)
            {
                _preview.AddToClassList(Hidden);
                return;
            }
            var b = cell.Element.worldBound;
            var top = _stage.WorldToLocal(new Vector2(b.x, b.y + b.height / 2)).y - PreviewSize / 2;
            _preview.style.top = Mathf.Clamp(top, 110, 1080 - PreviewSize - 20);
            var thumb = _panel.Thumb?.Invoke(cell.Piece) ?? default;
            Place(_previewArt, thumb, PreviewSize - 3, PreviewSize - PreviewInset, PreviewScale);
            _preview.EnableInClassList(Hidden, thumb.Texture == null);
        }

        private void OnCellDown(PointerDownEvent e, Cell cell)
        {
            if (e.button != 0) return;
            e.StopPropagation();
            SetHover(null);
            PieceTaken?.Invoke(cell.Piece, Pointer.current?.position.ReadValue() ?? Vector2.zero, false);
        }

        private void OnGridWheel(WheelEvent e)
        {
            // HTML: wheel da janela, uma página de linha por giro; a mesa não recebe a roda.
            e.StopPropagation();
            Page(Math.Sign(e.delta.y));
        }

        private void OnUp() => Page(-1);

        private void OnDown() => Page(1);

        private void Page(int delta)
        {
            _pageRow += delta;
            BuildGrid();
        }

        // ---- A lista: clique abre, clique duplo renomeia, arrastar sobre outro monte junta (HTML: K, c2, _). ----

        private void OnRowDown(PointerDownEvent e, string id, VisualElement row)
        {
            if (e.button != 0 || _renaming != null) return;
            if (_lastClick.Id == id && Time.unscaledTime - _lastClick.Time <= DoubleClick)
            {
                _lastClick = default;
                StartRename(id);
                return;
            }
            _drag = new RowDrag { Id = id, Row = row, From = Logical(e.position), Pointer = e.pointerId };
            row.CapturePointer(e.pointerId);
        }

        private void OnRowMove(PointerMoveEvent e)
        {
            var d = _drag;
            if (d == null || e.pointerId != d.Pointer) return;
            var at = Logical(e.position);
            if (!d.Moved && Vector2.Distance(at, d.From) < DragStart) return;
            if (!d.Moved)
            {
                d.Moved = true;
                var r = Row(d.Id);
                _ghostSwatch.Clear();
                Paint(_ghostSwatch, r);
                _ghostName.text = NameOf(d.Id);
                _ghost.RemoveFromClassList(Hidden);
                d.Row.AddToClassList("t06-trilho__linha--arrastando");
            }
            _ghost.style.left = at.x - 80;
            _ghost.style.top = at.y - 22;
            string target = null;
            foreach (var kv in _rowById)
                if (kv.Key != d.Id && kv.Value.worldBound.Contains(e.position))
                    target = kv.Key;
            foreach (var kv in _rowById) kv.Value.EnableInClassList("t06-trilho__linha--alvo", kv.Key == target);
            d.Target = target;
        }

        private void OnRowUp(PointerUpEvent e)
        {
            var d = _drag;
            if (d == null || e.pointerId != d.Pointer) return;
            EndDrag();
            if (!d.Moved)
            {
                _lastClick = (d.Id, Time.unscaledTime);
                var id = d.Id;
                // HTML: _, o clique simples espera 260 ms pelo segundo.
                _root.schedule.Execute(() =>
                {
                    if (_lastClick.Id == id && _renaming == null && _rowById.ContainsKey(id)) Open(id);
                }).ExecuteLater((long)(DoubleClick * 1000) + 10);
                return;
            }
            if (d.Target != null) Command?.Invoke(new PileCommand(PileCommandKind.Merge, d.Id, target: d.Target));
        }

        private void EndDrag()
        {
            var d = _drag;
            _drag = null;
            if (d == null) return;
            if (d.Row.HasPointerCapture(d.Pointer)) d.Row.ReleasePointer(d.Pointer);
            _ghost.AddToClassList(Hidden);
            d.Row.RemoveFromClassList("t06-trilho__linha--arrastando");
            foreach (var r in _rowById.Values) r.RemoveFromClassList("t06-trilho__linha--alvo");
        }

        // HTML: H, setas andam pela lista, → abre, F2 renomeia, a tecla de menu abre o menu.
        private void OnRowKey(KeyDownEvent e, string id, VisualElement row)
        {
            switch (e.keyCode)
            {
                case KeyCode.RightArrow:
                    e.StopPropagation();
                    Open(id);
                    break;
                case KeyCode.F2:
                    e.StopPropagation();
                    StartRename(id);
                    break;
                case KeyCode.Menu:
                    e.StopPropagation();
                    OpenMenu(id, row);
                    break;
            }
        }

        // HTML: Q2, abre o monte na primeira página.
        private void Open(string id)
        {
            if (Row(id) == null) return;
            _lastClick = default;
            _openId = id;
            _pageRow = 0;
            Rebuild();
        }

        // HTML: _2, volta à lista.
        private void CloseOpen()
        {
            var id = _openId;
            _openId = null;
            Rebuild();
            if (id != null && _rowById.TryGetValue(id, out var row)) row.Focus();
        }

        private void OnOpenNameDown(PointerDownEvent e)
        {
            if (e.button == 0 && e.clickCount == 2 && _openId != null) StartRename(_openId);
        }

        private void OnOpenHeadContext(ContextClickEvent e)
        {
            if (_openId != null) OpenMenu(_openId, _menuButton);
        }

        private void OnMenuButton()
        {
            if (_openId != null) OpenMenu(_openId, _menuButton);
        }

        private void OnNew() => Command?.Invoke(new PileCommand(PileCommandKind.New));

        private void OnReturnAll()
        {
            _openId = null;
            Command?.Invoke(new PileCommand(PileCommandKind.ReturnAll));
        }

        private void OnUndo() => Command?.Invoke(new PileCommand(PileCommandKind.Undo));

        private void OnReturn()
        {
            if (_openId != null) Command?.Invoke(new PileCommand(PileCommandKind.Return, _openId));
        }

        private void OnSpread()
        {
            if (_openId != null) Command?.Invoke(new PileCommand(PileCommandKind.Spread, _openId));
        }

        // ---- Renomear (HTML: r2): o campo no lugar do nome; Enter ou sair grava, Esc desiste. ----

        private void OnMat() => PileOrder(PileCommandKind.ExtendMat);

        private void OnMatFocus() => PileOrder(PileCommandKind.FocusMat);

        private void OnMatTidy() => PileOrder(PileCommandKind.TidyMat);

        private void OnMatGather() => PileOrder(PileCommandKind.GatherMat);

        private void OnMatStore() => PileOrder(PileCommandKind.StoreMat);

        private void PileOrder(PileCommandKind kind)
        {
            if (_openId != null) Command?.Invoke(new PileCommand(kind, _openId));
        }

        private void StartRename(string id)
        {
            var r = Row(id);
            if (r == null || _renaming != null) return;
            CloseMenu();
            _renaming = id;
            _renameDone = false;
            _renameField = new TextField { maxLength = TablePiles.NameLength, value = NameOf(id) };
            _renameField.AddToClassList("t06-trilho__renomear");
            _renameField.RegisterCallback<KeyDownEvent>(OnRenameKey, TrickleDown.TrickleDown);
            _renameField.RegisterCallback<FocusOutEvent>(_ => FinishRename(true));
            if (_openId == id)
            {
                _openName.AddToClassList(Hidden);
                _openHead.Insert(_openHead.IndexOf(_openName) + 1, _renameField);
            }
            else if (_rowById.TryGetValue(id, out var row))
            {
                row.Clear();
                row.Add(Swatch(r));
                row.Add(_renameField);
            }
            else
            {
                _renaming = null;
                return;
            }
            _renameField.schedule.Execute(() =>
            {
                _renameField?.Focus();
                _renameField?.SelectAll();
            });
        }

        private void OnRenameKey(KeyDownEvent e)
        {
            // A mesa não lê as teclas do nome (HTML: stopPropagation).
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
            {
                e.StopPropagation();
                FinishRename(true);
            }
            else if (e.keyCode == KeyCode.Escape)
            {
                e.StopPropagation();
                FinishRename(false);
            }
        }

        private void FinishRename(bool keep)
        {
            if (_renaming == null || _renameDone) return;
            _renameDone = true;
            var id = _renaming;
            var text = _renameField?.value ?? "";
            _renaming = null;
            _renameField?.RemoveFromHierarchy();
            _renameField = null;
            _openName.RemoveFromClassList(Hidden);
            if (keep && text.Trim() != NameOf(id))
                Command?.Invoke(new PileCommand(PileCommandKind.Rename, id, text));
            _shownHash = 0;
            Rebuild();
        }

        private void CancelRename()
        {
            if (_renaming == null) return;
            _renameDone = true;
            _renaming = null;
            _renameField?.RemoveFromHierarchy();
            _renameField = null;
            _openName?.RemoveFromClassList(Hidden);
        }

        // ---- O menu do monte (HTML: m2). ----

        private void OpenMenu(string id, VisualElement anchor)
        {
            var r = Row(id);
            if (r == null || _menu == null) return;
            CloseMenu();
            _menuId = id;
            _menu.Clear();
            _menu.Add(LabelOf(NameOf(id), "t06-menu-monte__nome"));
            _menu.Add(MenuItem(Text("bench.piles.rename"), () => StartRename(id)));
            var colors = new VisualElement();
            colors.AddToClassList("t06-menu-monte__cores");
            foreach (var hex in TablePiles.Palette)
            {
                var c = new Button { text = "", tooltip = hex };
                c.AddToClassList("t06-menu-monte__cor");
                if (hex == r.Swatch) c.AddToClassList("t06-menu-monte__cor--sel");
                c.style.backgroundColor = ColorOf(hex);
                var pick = hex;
                c.clicked += () =>
                {
                    CloseMenu();
                    Command?.Invoke(new PileCommand(PileCommandKind.Paint, id, pick));
                };
                colors.Add(c);
            }
            _menu.Add(colors);
            var n = r.Pieces.Count;
            _menu.Add(MenuItem(Text("bench.piles.return"), () => Command?.Invoke(new PileCommand(PileCommandKind.Return, id)),
                n == 0));
            _menu.Add(MenuItem(Text("bench.piles.spreadHere"),
                () => Command?.Invoke(new PileCommand(PileCommandKind.Spread, id)), n == 0));
            // HTML: m2, "Estender num tapete" (ou "Pôr no tapete"); com tapete, guardar e tirar.
            _menu.Add(MenuItem(Text(r.HasMat ? "bench.piles.mat.add" : "bench.piles.mat.extend"),
                () => Command?.Invoke(new PileCommand(PileCommandKind.ExtendMat, id)), n == 0));
            if (r.HasMat)
            {
                _menu.Add(MenuItem(Text("bench.piles.mat.store"),
                    () => Command?.Invoke(new PileCommand(PileCommandKind.StoreMat, id))));
                _menu.Add(MenuItem(Text("bench.piles.mat.remove"),
                    () => Command?.Invoke(new PileCommand(PileCommandKind.RemoveMat, id))));
            }
            var index = _panel.Rows.IndexOf(r);
            _menu.Add(MenuItem(Text("bench.piles.moveUp"),
                () => Command?.Invoke(new PileCommand(PileCommandKind.MoveUp, id)), index == 0));
            _menu.Add(MenuItem(Text("bench.piles.moveDown"),
                () => Command?.Invoke(new PileCommand(PileCommandKind.MoveDown, id)), index == _panel.Rows.Count - 1));
            var delete = MenuItem(Text("bench.piles.delete"), () =>
            {
                if (_openId == id) _openId = null;
                Command?.Invoke(new PileCommand(PileCommandKind.Delete, id));
            });
            delete.AddToClassList("t06-menu-monte__perigo");
            _menu.Add(delete);

            // HTML: left = max(20, min(x − 292, 1420)), top = clamp(y, 110, 610).
            var b = anchor.worldBound;
            var at = _stage.WorldToLocal(new Vector2(b.x, b.y));
            _menu.style.left = Mathf.Max(20, Mathf.Min(at.x - 292, 1420));
            _menu.style.top = Mathf.Clamp(at.y, 110, 610);
            _menu.RemoveFromClassList(Hidden);
            _menu.schedule.Execute(() => _menu.Q<Button>()?.Focus());
        }

        /// <inheritdoc />
        public void OpenMatMenu(string pileId, Vector2 screenPixel)
        {
            var panel = _panel ?? _known;
            PileRow r = null;
            if (panel != null)
                foreach (var row in panel.Rows)
                    if (row.Id == pileId)
                        r = row;
            if (r == null || !r.HasMat || _menu == null || _table == null) return;
            CloseMenu();
            CancelRename();
            _menuId = pileId;
            _menu.Clear();
            // HTML: I2, o nome, "N no tapete", Arrumar, Recolher, Guardar no trilho, Abrir no trilho e Tirar o tapete.
            _menu.Add(LabelOf(DisplayName(panel, pileId), "t06-menu-monte__nome"));
            _menu.Add(LabelOf(Text("bench.piles.mat.on", r.OnMat), "t06-menu-monte__sub"));
            _menu.Add(MenuItem(Text("bench.piles.mat.tidy"),
                () => Command?.Invoke(new PileCommand(PileCommandKind.TidyMat, pileId)), r.OnMat == 0));
            _menu.Add(MenuItem(Text("bench.piles.mat.gather"),
                () => Command?.Invoke(new PileCommand(PileCommandKind.GatherMat, pileId)), r.OnMat == 0));
            _menu.Add(MenuItem(Text("bench.piles.mat.store"),
                () => Command?.Invoke(new PileCommand(PileCommandKind.StoreMat, pileId))));
            _menu.Add(MenuItem(Text("bench.piles.mat.openInRail"), () =>
            {
                _openId = pileId;
                _pageRow = 0;
                _shownHash = 0;
                _keepOpen = true; // HTML: R1(true) e Q2, o trilho abre já no monte
                Command?.Invoke(new PileCommand(PileCommandKind.ShowRail, pileId));
            }));
            var remove = MenuItem(Text("bench.piles.mat.remove"),
                () => Command?.Invoke(new PileCommand(PileCommandKind.RemoveMat, pileId)));
            remove.AddToClassList("t06-menu-monte__perigo");
            _menu.Add(remove);

            // HTML: left = clamp(x − 20, 20, 1608), top = clamp(y + 18, 110, 780).
            var at = ToStage(screenPixel);
            _menu.style.left = Mathf.Clamp(at.x - 20, 20, 1608);
            _menu.style.top = Mathf.Clamp(at.y + 18, 110, 780);
            _menu.RemoveFromClassList(Hidden);
            _menu.schedule.Execute(() => _menu.Q<Button>(className: "t06-menu-monte__item")?.Focus());
        }

        private Button MenuItem(string text, Action act, bool disabled = false)
        {
            var b = new Button { text = text };
            b.AddToClassList("t06-menu-monte__item");
            b.SetEnabled(!disabled);
            b.clicked += () =>
            {
                CloseMenu();
                act();
            };
            return b;
        }

        private void CloseMenu()
        {
            _menuId = null;
            if (_menu == null) return;
            _menu.AddToClassList(Hidden);
            _menu.Clear();
        }

        // O aperto fora do menu o fecha (HTML: a2 no clique de fora).
        private void OnRootDown(PointerDownEvent e)
        {
            if (_menuId == null) return;
            if (e.target is VisualElement t && (t == _menu || _menu.Contains(t) || t == _menuButton)) return;
            CloseMenu();
        }

        /// <summary>A pausa ou as Opções estão por cima (A04).</summary>
        public bool Suspended { get; set; }

        private void Update()
        {
            if (_root?.panel == null || Suspended) return;
            var esc = Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                      Gamepad.current?.buttonEast.wasPressedThisFrame == true;
            // HTML: X1, o Esc fecha o menu, ou volta do monte aberto quando o foco está no trilho.
            if (esc && _renaming == null)
            {
                if (_suggestions != null) CloseSuggestionsByPlayer();
                else if (_menuId != null) CloseMenu();
                else if (_openId != null && Visible && _band.Contains(_root.panel.focusController.focusedElement as VisualElement))
                    CloseOpen();
            }

            // Uma peça sem desenho ainda (a arte da mesa não existia): tenta de novo.
            foreach (var c in _cells)
                if (!c.HasArt)
                {
                    var g = Geometry();
                    if (g.Cell > 0) PlaceArt(c, g.Cell - 4, g.Cell - 4 - 12, GridScale);
                }

            UpdatePad();
        }

        // HTML: o cursor do gamepad passa por cima (gp-hover); o A abre o monte, pega a peça ou aperta o botão.
        private void UpdatePad()
        {
            var visible = _cursor != null && _cursor.Visible && Visible;
            var under = visible ? PadTarget(_cursor.ScreenPixel) : null;
            if (under != _padHover)
            {
                _padHover?.RemoveFromClassList(PadHoverClass);
                _padHover?.RemoveFromClassList("t06-trilho__linha--gp");
                _padHover?.RemoveFromClassList("t06-trilho__cel--gp");
                _padHover = under;
                if (under != null)
                    under.AddToClassList(under.ClassListContains(RowClass) ? "t06-trilho__linha--gp" :
                        under.ClassListContains(CellClass) ? "t06-trilho__cel--gp" : PadHoverClass);
                var cell = _cells.Find(c => c.Element == under);
                if (cell != null) SetHover(cell);
                else if (_hover != null && visible) SetHover(null);
            }

            var pressed = visible && _cursor.Pressed;
            if (pressed && !_padWasPressed && under != null)
            {
                var cell = _cells.Find(c => c.Element == under);
                if (cell != null)
                {
                    SetHover(null);
                    PieceTaken?.Invoke(cell.Piece, _cursor.ScreenPixel, true);
                }
                else if (under.ClassListContains(RowClass))
                {
                    foreach (var kv in _rowById)
                        if (kv.Value == under)
                        {
                            Open(kv.Key);
                            break;
                        }
                }
                else
                    using (var e = NavigationSubmitEvent.GetPooled())
                    {
                        e.target = under;
                        under.SendEvent(e);
                    }
            }
            _padWasPressed = pressed;
        }

        private VisualElement PadTarget(Vector2 pixel)
        {
            var picked = _root.panel.Pick(ToPanel(pixel));
            for (var e = picked; e != null && e != _root; e = e.parent)
                if (e is Button || e.ClassListContains(RowClass) || e.ClassListContains(CellClass) ||
                    e.ClassListContains(SugRowClass))
                    return e.enabledInHierarchy ? e : null;
            return null;
        }

        // ---- Amostras (HTML: t0 e Xc): a cor com o desenho do padrão por cima. ----

        private VisualElement Swatch(PileRow r)
        {
            var s = new VisualElement { pickingMode = PickingMode.Ignore };
            s.AddToClassList("t06-amostra");
            Paint(s, r);
            return s;
        }

        private static void Paint(VisualElement swatch, PileRow r)
        {
            swatch.style.backgroundColor = ColorOf(r?.Swatch ?? "#A8A096");
            var pattern = new VisualElement { pickingMode = PickingMode.Ignore };
            pattern.AddToClassList("t06-amostra__padrao");
            var kind = r?.Pattern ?? 0;
            pattern.generateVisualContent += ctx => DrawPattern(ctx, kind);
            swatch.Add(pattern);
        }

        // HTML: aa[padrao], em px do CSS: listras a 45° (3 de 7), pontos (r 1,7 a cada 7), listras deitadas e em pé
        // (2 de 6), grade (1,5 a cada 6), xadrez (4 de 8) e listras a −45°.
        private static void DrawPattern(MeshGenerationContext ctx, int kind)
        {
            var rect = ctx.visualElement.contentRect;
            float w = rect.width, h = rect.height;
            if (w <= 0 || h <= 0) return;
            var p = ctx.painter2D;
            p.fillColor = PatternDark;
            p.strokeColor = PatternDark;
            switch (kind % TablePiles.Patterns)
            {
                case 0:
                case 6:
                    // Listras diagonais de 3 px a cada 7 px, medidos na perpendicular.
                    p.lineWidth = 3;
                    var step = 7 * Mathf.Sqrt(2);
                    for (var x = -h; x < w + h; x += step)
                    {
                        p.BeginPath();
                        if (kind % TablePiles.Patterns == 0)
                        {
                            p.MoveTo(new Vector2(x, h));
                            p.LineTo(new Vector2(x + h, 0));
                        }
                        else
                        {
                            p.MoveTo(new Vector2(x, 0));
                            p.LineTo(new Vector2(x + h, h));
                        }
                        p.Stroke();
                    }
                    break;
                case 1:
                    for (var y = 0f; y < h; y += 7)
                    for (var x = 0f; x < w; x += 7)
                    {
                        p.BeginPath();
                        p.Arc(new Vector2(x + 3.5f, y + 3.5f), 1.9f, 0, 360);
                        p.Fill();
                    }
                    break;
                case 2:
                    for (var y = 0f; y < h; y += 6) Box(p, 0, h - y - 2, w, 2);
                    break;
                case 3:
                    for (var x = 0f; x < w; x += 6) Box(p, x, 0, 2, h);
                    break;
                case 4:
                    for (var y = 0f; y < h; y += 6) Box(p, 0, y, w, 1.5f);
                    for (var x = 0f; x < w; x += 6) Box(p, x, 0, 1.5f, h);
                    break;
                case 5:
                    for (var y = 0f; y < h; y += 8)
                    for (var x = 0f; x < w; x += 8)
                    {
                        Box(p, x, y, 4, 4);
                        Box(p, x + 4, y + 4, 4, 4);
                    }
                    break;
            }
        }

        private static void Box(Painter2D p, float x, float y, float w, float h)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(x, y));
            p.LineTo(new Vector2(x + w, y));
            p.LineTo(new Vector2(x + w, y + h));
            p.LineTo(new Vector2(x, y + h));
            p.ClosePath();
            p.Fill();
        }

        // HTML: g2("voltar", 20), a seta para trás no viewBox 32 com traço 2.
        private static void DrawBack(MeshGenerationContext ctx)
        {
            var r = ctx.visualElement.contentRect;
            const float size = 20, k = size / 32f;
            var o = new Vector2((r.width - size) / 2, (r.height - size) / 2);
            var p = ctx.painter2D;
            p.strokeColor = ctx.visualElement.resolvedStyle.color;
            p.lineWidth = 2 * k;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(o + new Vector2(19, 7) * k);
            p.LineTo(o + new Vector2(10, 16) * k);
            p.LineTo(o + new Vector2(19, 25) * k);
            p.MoveTo(o + new Vector2(10, 16) * k);
            p.LineTo(o + new Vector2(24, 16) * k);
            p.Stroke();
        }

        // ---- Utilidades. ----

        private PileRow Row(string id)
        {
            if (_panel == null || id == null) return null;
            foreach (var r in _panel.Rows)
                if (r.Id == id)
                    return r;
            return null;
        }

        // HTML: V, o nome mostrado: o do jogador ou o da base; repetidos (sem caixa) ganham " 2", " 3".
        private string NameOf(string id) => DisplayName(_panel, id);

        /// <summary>
        /// D08 · o nome que o trilho mostra para o monte <paramref name="id"/> entre os de <paramref name="panel"/>: o do
        /// jogador ou o da base na língua do jogo, com " 2", " 3" nos repetidos (HTML: V e nomeMonte).
        /// </summary>
        public string DisplayName(PilesPanel panel, string id)
        {
            if (panel == null || id == null) return "";
            var seen = new Dictionary<string, int>();
            foreach (var r in panel.Rows)
            {
                var name = r.Name ?? BaseName(r.Base);
                var key = name.ToLowerInvariant();
                seen.TryGetValue(key, out var n);
                seen[key] = ++n;
                if (r.Id == id) return n > 1 ? $"{name} {n}" : name;
            }
            return "";
        }

        private static Color ColorOf(string hex) =>
            ColorUtility.TryParseHtmlString(hex, out var c) ? c : new Color(.66f, .63f, .59f);

        // HTML: .tap, a amostrinha (::before) e a borda tracejada.
        private static void Tap(VisualElement tap)
        {
            var swatch = new VisualElement { pickingMode = PickingMode.Ignore };
            swatch.AddToClassList("t06-tap__amostra");
            tap.Add(swatch);
            Dashes.Border(tap, TapEdge, 1, 6, 4, 3);
        }

        private static Label LabelOf(string text, string cls)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.AddToClassList(cls);
            return l;
        }

        private string Text(string key, params object[] args)
        {
            var entry = _table?.GetEntry(key);
            if (entry == null) return key;
            return args.Length == 0 ? entry.GetLocalizedString() : entry.GetLocalizedString(args);
        }

        private bool Contains(VisualElement e, Vector2 stagePoint)
        {
            if (e == null || e.ClassListContains(Hidden) || e.resolvedStyle.display == DisplayStyle.None) return false;
            var b = e.worldBound;
            var a = _stage.WorldToLocal(new Vector2(b.xMin, b.yMin));
            var c = _stage.WorldToLocal(new Vector2(b.xMax, b.yMax));
            return stagePoint.x >= a.x && stagePoint.x <= c.x && stagePoint.y >= a.y && stagePoint.y <= c.y;
        }

        private void Fit() => FitStage(_root, _stage);

        private static void FitStage(VisualElement root, VisualElement stage)
        {
            var size = root.layout.size;
            if (size.x <= 0 || size.y <= 0) return;
            var s = Mathf.Min(size.x / 1920f, size.y / 1080f);
            stage.style.scale = new Scale(new Vector3(s, s, 1));
            stage.style.left = (size.x - 1920 * s) / 2;
            stage.style.top = (size.y - 1080 * s) / 2;
        }

        private Vector2 ToPanel(Vector2 pixel) =>
            RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(pixel.x, Screen.height - pixel.y));

        private Vector2 ToStage(Vector2 pixel) => _stage.WorldToLocal(ToPanel(pixel));

        private Vector2 Logical(Vector2 panelPosition) => _stage.WorldToLocal(panelPosition);

        private void OnValidate()
        {
            if (_virtualCursor != null && !(_virtualCursor is IVirtualCursor)) _virtualCursor = null;
        }
    }
}
