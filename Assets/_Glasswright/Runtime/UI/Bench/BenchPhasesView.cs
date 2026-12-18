using System;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Bench;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D04 · a barra de fases da mesa (HTML: .t06-fases, o4, ra e gwFases): os passos separados por "·", o aceso em
    /// latão (no montar, com o chumbo, o vidro ou o anel), e os que vêm depois com o cadeado. Os textos vêm da tabela UI
    /// (bench.phase.*). A barra só muda quando os passos mudam: a bancada manda o mesmo valor a cada quadro.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchPhasesView : MonoBehaviour, IBenchPhases
    {
        private const string HiddenClass = "gw-fases-escondido";
        private static readonly Color LockInk = new Color32(0x7A, 0x62, 0x43, 0xFF); // HTML: stroke %237A6243

        [SerializeField] private UIDocument _document;

        [Tooltip("A tabela dos textos (UI): bench.phase.*.")]
        [SerializeField] private LocalizedStringTable _texts;

        private VisualElement _root, _stage, _bar;
        private StringTable _table;
        private TablePhases? _phases;
        private bool _drawn;

        /// <summary>A barra está à vista (para os testes).</summary>
        public bool Shown => _phases is { Shown: true } && _root != null && !_root.ClassListContains(HiddenClass);

        /// <summary>Os textos dos passos, da esquerda (para os testes).</summary>
        public string[] StepTexts => _bar?.Query<Label>(className: "t06-fases__texto").ToList()
            .ConvertAll(l => l.text).ToArray();

        /// <summary>O texto do passo aceso (para os testes).</summary>
        public string ActiveText => _bar?.Q(className: "t06-fases__f--ativa")?.Q<Label>()?.text;

        /// <summary>Quantos passos têm o cadeado (para os testes).</summary>
        public int LockedCount => _bar?.Query(className: "t06-fases__f--trancada").ToList().Count ?? 0;

        /// <summary>O texto da chave na língua atual, ou null enquanto a tabela não carregou.</summary>
        public string Text(string key, params object[] args) => _table?.GetEntry(key)?.GetLocalizedString(args);

        private void OnEnable()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _root = _document.rootVisualElement?.Q("fases-root");
            if (_root == null) return;
            _stage = _root.Q("fases-stage");
            _bar = _root.Q("fases-bar");
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged += OnTable;
            _drawn = false;
            Refresh();
        }

        private void OnDisable()
        {
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged -= OnTable;
        }

        private void OnTable(StringTable table)
        {
            _table = table;
            _drawn = false;
            Refresh();
        }

        /// <inheritdoc />
        public void Show(TablePhases? phases)
        {
            if (_drawn && Nullable.Equals(phases, _phases)) return;
            _phases = phases;
            _drawn = false;
            Refresh();
        }

        private void Refresh()
        {
            if (_root == null) return;
            _drawn = true;
            var shown = _phases is { Shown: true };
            _root.EnableInClassList(HiddenClass, !shown);
            _bar.Clear();
            if (!shown) return;
            var p = _phases.Value;
            for (var i = 0; i < p.Count; i++)
            {
                if (i > 0) _bar.Add(MakeLabel("·", "t06-fases__sep"));
                var step = p.StepAt(i);
                var active = step == p.Active;
                var locked = !active && p.Locked(i);
                var f = new VisualElement { pickingMode = PickingMode.Ignore };
                f.AddToClassList("t06-fases__f");
                f.EnableInClassList("t06-fases__f--ativa", active);
                f.EnableInClassList("t06-fases__f--trancada", locked);
                if (locked)
                {
                    var lockIcon = new VisualElement { pickingMode = PickingMode.Ignore };
                    lockIcon.AddToClassList("t06-fases__cadeado");
                    lockIcon.generateVisualContent += DrawLock;
                    f.Add(lockIcon);
                }
                f.Add(MakeLabel(StepText(p, step, active), "t06-fases__texto"));
                _bar.Add(f);
            }
        }

        private static Label MakeLabel(string text, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }

        // HTML: p.t06.fases[...] e ra() para o montar aceso.
        private string StepText(TablePhases p, PhaseStep step, bool active)
        {
            switch (step)
            {
                case PhaseStep.Clean: return Text("bench.phase.clean") ?? "";
                case PhaseStep.OpenBox: return Text("bench.phase.openBox") ?? "";
                case PhaseStep.Solder: return Text("bench.phase.solder") ?? "";
                case PhaseStep.Polish: return Text("bench.phase.polish") ?? "";
            }
            var assemble = Text("bench.phase.assemble") ?? "";
            if (!active) return assemble;
            switch (p.Sub)
            {
                case AssembleSub.Lead: return assemble + " · " + Text("bench.phase.sub.lead");
                case AssembleSub.Glass: return assemble + " · " + Text("bench.phase.sub.glass");
                case AssembleSub.Ring: return assemble + " · " + Text("bench.phase.sub.ring", p.Ring, p.Rings);
                default: return assemble;
            }
        }

        // HTML: o cadeado do ::before (viewBox 24, traço 2,2, pontas redondas): rect x 5 y 11 14 × 9 rx 2 e o arco
        // M8 11V8a4 4 0 0 1 8 0v3.
        private static void DrawLock(MeshGenerationContext ctx)
        {
            var k = ctx.visualElement.contentRect.width / 24f;
            var p = ctx.painter2D;
            p.strokeColor = LockInk;
            p.lineWidth = 2.2f * k;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(7, 11) * k);
            p.LineTo(new Vector2(17, 11) * k);
            p.ArcTo(new Vector2(19, 11) * k, new Vector2(19, 13) * k, 2 * k);
            p.LineTo(new Vector2(19, 18) * k);
            p.ArcTo(new Vector2(19, 20) * k, new Vector2(17, 20) * k, 2 * k);
            p.LineTo(new Vector2(7, 20) * k);
            p.ArcTo(new Vector2(5, 20) * k, new Vector2(5, 18) * k, 2 * k);
            p.LineTo(new Vector2(5, 13) * k);
            p.ArcTo(new Vector2(5, 11) * k, new Vector2(7, 11) * k, 2 * k);
            p.ClosePath();
            p.Stroke();
            p.BeginPath();
            p.MoveTo(new Vector2(8, 11) * k);
            p.LineTo(new Vector2(8, 8) * k);
            p.Arc(new Vector2(12, 8) * k, 4 * k, 180f, 360f);
            p.LineTo(new Vector2(16, 11) * k);
            p.Stroke();
        }

        // A tela lógica de 1920 × 1080 cabe na janela (como os avisos e a barra do topo).
        private void Fit()
        {
            var size = _root.layout.size;
            if (size.x <= 0 || size.y <= 0) return;
            var k = Mathf.Min(size.x / 1920f, size.y / 1080f);
            _stage.style.scale = new Scale(new Vector3(k, k, 1));
            _stage.style.left = (size.x - 1920 * k) / 2;
            _stage.style.top = (size.y - 1080 * k) / 2;
        }
    }
}
