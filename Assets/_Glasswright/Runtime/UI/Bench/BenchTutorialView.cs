using System.Collections.Generic;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Bench;
using Glasswright.Framework.Input;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D10 · os textos do tutorial por cima da mesa no montar: o objetivo no topo (HTML: X4, .t06-objetivo), a barra de
    /// dicas no pé (HTML: gwD, .gw-dicas), os textos que flutuam (HTML: ftx_flutua: "Borda completa", "Metade", "Isso.")
    /// e a pílula do girar da mão do gesto (HTML: A5 girar, o rotulo do k7). Só mostra: o estado vem do
    /// <see cref="IBenchTutorial"/> ligado no Inspector, o dispositivo do cursor do gamepad (HTML: P3) e os textos, da
    /// Localization (tabela UI). Depois da camada da mão do gesto (115), para ler a pose do mesmo quadro.
    /// </summary>
    [DefaultExecutionOrder(120)]
    public sealed class BenchTutorialView : MonoBehaviour
    {
        private const string ObjectiveVisibleClass = "t06-objetivo--visivel";
        private const string HintsVisibleClass = "gw-dicas--visivel";
        private const string MarkClass = "gw-flutua";
        private const string MilestoneClass = "gw-flutua--marco";

        // HTML: .t06-objetivo.ftxA-preso, centrado a 100 px do topo; .gw-dicas centrada a 98 px do pé.
        private static readonly double2 ObjectiveAnchor = new double2(TableLayout.ScreenWidth / 2, TableObjective.Top);
        private static readonly double2 HintsAnchor =
            new double2(TableLayout.ScreenWidth / 2, TableLayout.ScreenHeight - TableHintBar.Bottom);

        [SerializeField] private UIDocument _document;

        [Tooltip("O dono da mesa (implementa IBenchTutorial).")]
        [SerializeField] private MonoBehaviour _source;

        [Tooltip("O cursor do gamepad (implementa IVirtualCursor): à vista, a barra mostra os botões do gamepad (HTML: P3).")]
        [SerializeField] private MonoBehaviour _virtualCursor;

        [Header("Objetivo (HTML: p.t06.objetivo)")]
        [SerializeField] private LocalizedString _objective;

        [Header("Barra de dicas (HTML: gwDicasRender)")]
        [SerializeField] private LocalizedString _hintDrag;
        [SerializeField] private LocalizedString _hintPause;
        [SerializeField] private LocalizedString _hintReference;
        [SerializeField] private LocalizedString _hintPickDrop;
        [SerializeField] private LocalizedString _hintRotate;
        [SerializeField] private LocalizedString _hintPiles;

        [Header("Textos que flutuam (HTML: ftx_t)")]
        [SerializeField] private LocalizedString _markNice;
        [SerializeField] private LocalizedString _markBorder;
        [SerializeField] private LocalizedString _markHalf;

        [Header("Girar (HTML: k7 girar, rotulo)")]
        [Tooltip("{0} a tecla de girar (HTML: p.t06.girarDica(S1(\"girar\"))).")]
        [SerializeField] private LocalizedString _rotateMouse;
        [Tooltip("A tecla de girar no teclado (HTML: S1(\"girar\") || \"R\").")]
        [SerializeField] private string _rotateKey = "R";
        [Tooltip("Os botões de girar no gamepad (HTML: \"LB · RB\").")]
        [SerializeField] private string _rotatePad = "LB · RB";

        private IBenchTutorial _tutorial;
        private IVirtualCursor _cursor;
        private VisualElement _root;
        private VisualElement _objectiveAnchor;
        private Label _objectiveLabel;
        private VisualElement _hintsAnchor;
        private VisualElement _hints;
        private VisualElement _marks;
        private Label _rotate;
        private readonly List<Label> _markLabels = new List<Label>();
        private readonly Dictionary<TableMark, double2> _markCenters = new Dictionary<TableMark, double2>();
        private readonly List<TableMark> _stale = new List<TableMark>();
        private Locale _locale;
        private (bool pad, bool rotation)? _hintsShown;
        private bool? _rotateShownPad;
        private bool _objectiveText;

        /// <summary>O texto do objetivo na tela; null escondido.</summary>
        internal string ObjectiveText => _objectiveLabel != null && _objectiveLabel.ClassListContains(ObjectiveVisibleClass)
            ? _objectiveLabel.text
            : null;

        /// <summary>Os textos da barra de dicas na tela (teclas e rótulos, na ordem); vazio escondida.</summary>
        internal IEnumerable<string> HintTexts
        {
            get
            {
                if (_hints == null || !_hints.ClassListContains(HintsVisibleClass)) yield break;
                foreach (var l in _hints.Query<Label>().ToList()) yield return l.text;
            }
        }

        /// <summary>Os textos que flutuam na tela, com a opacidade.</summary>
        internal IEnumerable<(string text, float opacity)> MarkTexts
        {
            get
            {
                foreach (var l in _markLabels)
                    if (l.style.display == DisplayStyle.Flex)
                        yield return (l.text, l.style.opacity.value);
            }
        }

        /// <summary>O texto da pílula do girar; null escondida.</summary>
        internal string RotateText => _rotate != null && _rotate.style.display == DisplayStyle.Flex ? _rotate.text : null;

        private void OnEnable()
        {
            _tutorial = _source as IBenchTutorial;
            _cursor = _virtualCursor as IVirtualCursor;
            _root = _document != null ? _document.rootVisualElement : null;
            _objectiveAnchor = _root?.Q("tutorial-objective-anchor");
            _objectiveLabel = _root?.Q<Label>("tutorial-objective");
            _hintsAnchor = _root?.Q("tutorial-hints-anchor");
            _hints = _root?.Q("tutorial-hints");
            _marks = _root?.Q("tutorial-marks");
            _rotate = _root?.Q<Label>("tutorial-rotate");
        }

        private void LateUpdate()
        {
            if (_objectiveLabel == null || _objectiveLabel.panel == null) return;
            if (_locale != LocalizationSettings.SelectedLocale)
            {
                _locale = LocalizationSettings.SelectedLocale;
                _hintsShown = null;
                _rotateShownPad = null;
                _objectiveText = false;
                foreach (var l in _markLabels) l.userData = null;
            }
            UpdateObjective();
            UpdateHints();
            UpdateMarks();
            UpdateRotate();
        }

        // HTML: na, o texto do objetivo, centrado no topo.
        private void UpdateObjective()
        {
            var visible = _tutorial?.Objective?.Visible == true;
            _objectiveLabel.EnableInClassList(ObjectiveVisibleClass, visible);
            if (!visible) return;
            if (!_objectiveText)
            {
                _objectiveText = true;
                _objectiveLabel.text = _objective.GetLocalizedString();
            }
            PlaceOnScreen(_objectiveAnchor, ObjectiveAnchor);
        }

        // HTML: gwDicasTick e gwDicasRender, a barra refeita quando troca o dispositivo.
        private void UpdateHints()
        {
            var visible = _tutorial?.Hints?.Visible == true;
            _hints.EnableInClassList(HintsVisibleClass, visible);
            if (!visible) return;
            var state = (_cursor?.Visible == true, _tutorial.Rotation);
            if (_hintsShown != state)
            {
                _hintsShown = state;
                _hints.Clear();
                var first = true;
                foreach (var item in TableHintBar.Items(state.Item1, state.Item2))
                {
                    var it = new VisualElement { pickingMode = PickingMode.Ignore };
                    it.AddToClassList("gw-dicas__it");
                    if (first) it.AddToClassList("gw-dicas__it--primeiro");
                    first = false;
                    var firstLabel = true;
                    foreach (var key in item.Keys)
                    {
                        var k = new Label(key) { pickingMode = PickingMode.Ignore };
                        k.AddToClassList("gw-kbd");
                        if (firstLabel) k.AddToClassList("gw-dicas__primeiro");
                        firstLabel = false;
                        it.Add(k);
                    }
                    var text = new Label(HintString(item.Text).GetLocalizedString()) { pickingMode = PickingMode.Ignore };
                    if (firstLabel) text.AddToClassList("gw-dicas__primeiro");
                    it.Add(text);
                    _hints.Add(it);
                }
            }
            PlaceOnScreen(_hintsAnchor, HintsAnchor);
        }

        // HTML: ftx_flutua, o elemento no ponto da tela da hora em que aparece, com a opacidade das chaves.
        private void UpdateMarks()
        {
            var marks = _tutorial?.Marks?.Marks;
            var shown = 0;
            var reduced = _tutorial?.ReducedMotion == true;
            for (var i = 0; marks != null && i < marks.Count; i++)
            {
                var m = marks[i];
                if (!m.Shown) continue;
                if (!_markCenters.TryGetValue(m, out var center))
                {
                    center = m.Center(_tutorial.TableToLogical(m.Anchor));
                    _markCenters[m] = center;
                }
                var label = MarkLabel(shown++);
                if (label.userData != m)
                {
                    label.userData = m;
                    label.text = MarkString(m.Text).GetLocalizedString();
                    label.EnableInClassList(MilestoneClass, m.Milestone);
                }
                label.style.display = DisplayStyle.Flex;
                label.style.opacity = (float)m.Opacity(reduced);
                PlaceOnScreen(label, center);
            }
            for (var i = shown; i < _markLabels.Count; i++) _markLabels[i].style.display = DisplayStyle.None;
            if (_markCenters.Count == 0) return;
            _stale.Clear();
            foreach (var m in _markCenters.Keys)
                if (marks == null || !Contains(marks, m))
                    _stale.Add(m);
            foreach (var m in _stale) _markCenters.Remove(m);
        }

        // HTML: A5 girar, a pílula acima da peça, no tamanho da mesa.
        private void UpdateRotate()
        {
            var pose = _tutorial?.GesturePose ?? default;
            if (!pose.Label || pose.LabelAlpha <= 0)
            {
                _rotate.style.display = DisplayStyle.None;
                return;
            }
            var pad = _cursor?.Visible == true;
            if (_rotateShownPad != pad)
            {
                _rotateShownPad = pad;
                _rotate.text = pad ? _rotatePad : _rotateMouse.GetLocalizedString(_rotateKey);
            }
            _rotate.style.display = DisplayStyle.Flex;
            _rotate.style.opacity = (float)pose.LabelAlpha;
            var at = ToPanel(_tutorial.TableToScreenPixel(pose.LabelAnchor));
            var probe = ToPanel(_tutorial.TableToScreenPixel(pose.LabelAnchor + new double2(100, 0)));
            var k = Vector2.Distance(at, probe) / 100;
            _rotate.style.left = at.x;
            _rotate.style.top = at.y;
            _rotate.style.scale = new Scale(new Vector3(k, k, 1));
        }

        private Label MarkLabel(int i)
        {
            if (i < _markLabels.Count) return _markLabels[i];
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList(MarkClass);
            label.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
            _marks.Add(label);
            _markLabels.Add(label);
            return label;
        }

        private static bool Contains(IReadOnlyList<TableMark> marks, TableMark m)
        {
            for (var i = 0; i < marks.Count; i++)
                if (marks[i] == m)
                    return true;
            return false;
        }

        private LocalizedString HintString(TableHint hint) => hint switch
        {
            TableHint.Drag => _hintDrag,
            TableHint.Pause => _hintPause,
            TableHint.Reference => _hintReference,
            TableHint.PickDrop => _hintPickDrop,
            TableHint.Rotate => _hintRotate,
            _ => _hintPiles,
        };

        private LocalizedString MarkString(TableMarkText text) => text switch
        {
            TableMarkText.Border => _markBorder,
            TableMarkText.Half => _markHalf,
            _ => _markNice,
        };

        // Um elemento da tela da mesa (1920 × 1080) no lugar e na escala em que a mesa está na janela.
        private void PlaceOnScreen(VisualElement e, double2 logical)
        {
            var at = ToPanel(_tutorial.LogicalToScreenPixel(logical));
            var probe = ToPanel(_tutorial.LogicalToScreenPixel(logical + new double2(100, 0)));
            var k = Vector2.Distance(at, probe) / 100;
            e.style.left = at.x;
            e.style.top = at.y;
            e.style.scale = new Scale(new Vector3(k, k, 1));
        }

        // A janela tem y para cima; o painel, para baixo.
        private Vector2 ToPanel(Vector2 pixel) =>
            RuntimePanelUtils.ScreenToPanel(_objectiveLabel.panel, new Vector2(pixel.x, Screen.height - pixel.y));

        private void OnValidate()
        {
            if (_source != null && !(_source is IBenchTutorial)) _source = null;
            if (_virtualCursor != null && !(_virtualCursor is IVirtualCursor)) _virtualCursor = null;
        }
    }
}
