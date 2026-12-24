using System.Globalization;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Windows;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C09 · a ficha à direita da medição: o croqui da janela com as cotas, a soma e o nome do arco, o rodapé e o carimbo
    /// da última leitura. HTML: #ficha, z0, GWcroqui e GWJUICE.selo.
    /// </summary>
    public sealed class MeasureCardView : MonoBehaviour
    {
        private const string HiddenClass = "gw-ficha--oculta";
        private const string ArchedClass = "gw-ficha--arco";
        private const string MissingClass = "gw-ficha__cota--falta";
        private const string PencilClass = "gw-ficha__cota--lapis";

        // Da linha de base ao topo da caixa do Label: a ascendente da Cormorant Garamond.
        private const float Ascent = 0.924f;
        private const float MainSize = 35, SmallSize = 25, LabelWidth = 300;

        private static readonly Color Ink = new Color(59 / 255f, 42 / 255f, 20 / 255f);
        private static readonly Color Pen = new Color(96 / 255f, 88 / 255f, 74 / 255f, 0.75f);
        private static readonly Color Focus = new Color(122 / 255f, 74 / 255f, 16 / 255f);
        private static readonly Color GlassFill = new Color(150 / 255f, 138 / 255f, 112 / 255f, 0.13f);
        private static readonly Color OutlineColor = new Color(93 / 255f, 86 / 255f, 74 / 255f);

        [SerializeField] private UIDocument _document;

        [Tooltip("\"JANELA · {0}\", com o lugar")]
        [SerializeField] private LocalizedString _title;

        [Tooltip("\"nascente\"")]
        [SerializeField] private LocalizedString _springing;

        [Tooltip("e1b507ec: \"{0} + {1} = {2} de altura\"")]
        [SerializeField] private LocalizedString _sum;

        [Tooltip("O nome do arco: pleno, abatido com raio, ogiva com raio (4fd7e574, 4a8a1ac9, ad8d975b).")]
        [SerializeField] private LocalizedString[] _archNames = new LocalizedString[3];

        [Tooltip("b01fc4e7: \"Sem pressa. Dá para conferir de novo.\"")]
        [SerializeField] private LocalizedString _noHurry;

        [Tooltip("9da142ac: \"{0} Guardar a ficha · vai para o caderno e para a oficina\"")]
        [SerializeField] private LocalizedString _keep;

        [Tooltip("632108e0: \"{0} · medida justa\"")]
        [SerializeField] private LocalizedString _exactSeal;

        [Tooltip("4ff4254e: \"{0} · boa medida\"")]
        [SerializeField] private LocalizedString _goodSeal;

        [Tooltip("debb1b96: \"boa medida\"")]
        [SerializeField] private LocalizedString _fairSeal;

        private readonly Label[] _values = new Label[4];
        private readonly Label[] _precisions = new Label[4];
        private VisualElement _root, _canvas, _sumRow;
        private Label _titleLabel, _springLabel, _sumLabel, _archLabel, _footer, _seal;
        private DimensionSketch _sketch;
        private MeasureSession _session;
        private WindowShape _shape;
        private DimensionKind? _pencil;

        /// <summary>A ficha está na tela.</summary>
        public bool Shown => _root != null && !_root.ClassListContains(HiddenClass);

        internal string TitleText => _titleLabel?.text;
        internal string FooterText => _footer?.text;
        internal string SumText => Visible(_sumRow) ? _sumLabel.text + "|" + _archLabel.text : "";
        internal string SealText => Visible(_seal) ? _seal.text : "";
        internal string ValueText(int index) => _values[index].text;
        internal string PrecisionText(int index) => Visible(_precisions[index]) ? _precisions[index].text : "";

        private static bool Visible(VisualElement e) => e != null && e.style.display != DisplayStyle.None;

        private static void SetVisible(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        private void OnEnable()
        {
            var doc = _document != null ? _document.rootVisualElement : null;
            if (doc == null) return;
            _root = doc.Q("ficha");
            _canvas = doc.Q("ficha-canvas");
            _titleLabel = doc.Q<Label>("ficha-titulo");
            _springLabel = doc.Q<Label>("ficha-nascente");
            _sumRow = doc.Q("ficha-soma-linha");
            _sumLabel = doc.Q<Label>("ficha-soma");
            _archLabel = doc.Q<Label>("ficha-arco");
            _footer = doc.Q<Label>("ficha-rodape");
            _seal = doc.Q<Label>("ficha-selo");
            for (var i = 0; i < _values.Length; i++)
            {
                _values[i] = doc.Q<Label>("ficha-cota-" + (i + 1));
                _precisions[i] = doc.Q<Label>("ficha-precisao-" + (i + 1));
            }
            _canvas.generateVisualContent += Draw;
        }

        private void OnDisable()
        {
            if (_canvas != null) _canvas.generateVisualContent -= Draw;
        }

        /// <summary>Abre a ficha em branco (HTML: GWfichaOn ao entrar).</summary>
        public void Open(MeasureSession session, WindowShape shape, DimensionSketch sketch, string place, string keepGlyph)
        {
            if (_root == null) return;
            _session = session;
            _shape = shape;
            _sketch = sketch;
            _titleLabel.text = Format(_title, place.ToUpper(Culture()));
            _root.EnableInClassList(ArchedClass, sketch.Arched);
            SetVisible(_springLabel, sketch.Arched);
            _springLabel.text = _springing.GetLocalizedString();
            var u = (float)sketch.Unit;
            _springLabel.style.left = (float)sketch.Window.x + u * 0.5f;
            _springLabel.style.top = (float)sketch.SpringY - u * 0.4f - Ascent * SmallSize;
            _root.RemoveFromClassList(HiddenClass);
            Refresh(keepGlyph);
        }

        /// <summary>Escreve as cotas já medidas, sem lápis nem carimbo (HTML: Oe.ficha(z0) apaga o carimbo).</summary>
        public void Refresh(string keepGlyph)
        {
            if (!Shown) return;
            _pencil = null;
            SetVisible(_seal, false);
            for (var i = 0; i < _values.Length; i++) WriteValue(i);
            int? spring = null, rise = null;
            for (var i = 0; i < _session.Step; i++)
            {
                var d = _session.Dimensions[i];
                if (d.Kind == DimensionKind.Spring) spring = d.Real;
                else if (d.Kind == DimensionKind.Rise) rise = d.Real;
            }
            SetVisible(_sumRow, spring != null && rise != null);
            if (spring != null && rise != null) _sumLabel.text = Format(_sum, spring, rise, spring + rise);
            _archLabel.text = _sketch.Arched && _session.Done ? ArchName() : "";
            _footer.text = _session.Done ? Format(_keep, keepGlyph) : _noHurry.GetLocalizedString();
            _canvas.MarkDirtyRepaint();
        }

        /// <summary>O número lido, a lápis, antes de o certo entrar a tinta (HTML: n.lp[d]).</summary>
        public void ShowPencil(DimensionKind kind, double reading)
        {
            if (!Shown) return;
            for (var i = 0; i < _session.Dimensions.Count; i++)
            {
                if (_session.Dimensions[i].Kind != kind) continue;
                _pencil = kind;
                _values[i].AddToClassList(PencilClass);
                // HTML: cmTxt, uma casa e a vírgula da língua.
                _values[i].text = (math.floor(reading * 10 + 0.5) / 10).ToString("0.#", Culture());
                SetVisible(_precisions[i], false);
                Center(i, _session.Dimensions[i]);
                _canvas.MarkDirtyRepaint();
            }
        }

        /// <summary>O carimbo da leitura (HTML: selo com 632108e0, 4ff4254e ou debb1b96).</summary>
        public void ShowSeal(DimensionKind kind, MeasureGrade grade)
        {
            if (!Shown || grade == MeasureGrade.Far) return;
            _seal.text = (grade == MeasureGrade.Fair ? _fairSeal.GetLocalizedString()
                : Format(grade == MeasureGrade.Exact ? _exactSeal : _goodSeal, Precision(kind, grade))).ToUpper(Culture());
            SetVisible(_seal, true);
        }

        /// <summary>Esconde a ficha ao sair da medição.</summary>
        public void Hide() => _root?.AddToClassList(HiddenClass);

        private void WriteValue(int i)
        {
            var value = _values[i];
            var precision = _precisions[i];
            var used = i < _session.Dimensions.Count;
            SetVisible(value, used);
            SetVisible(precision, false);
            if (!used) return;
            var d = _session.Dimensions[i];
            var known = i < _session.Step;
            value.RemoveFromClassList(PencilClass);
            value.EnableInClassList(MissingClass, !known);
            value.text = known ? d.Real + " cm" : "?";
            var grade = known ? _session.GradeFor(d.Kind) : null;
            if (grade == null)
            {
                Center(i, d);
                return;
            }
            SetVisible(precision, true);
            var line = _sketch.Line(d, true);
            var at = Anchor(line);
            var u = (float)_sketch.Unit;
            var text = Precision(d.Kind, grade.Value);
            if (line.Vertical)
            {
                precision.text = "\u00B7 " + text;
                Place(value, at, MainSize, LabelWidth + 0.15f * u, TextAnchor.UpperRight, true);
                Place(precision, at, SmallSize, -0.15f * u, TextAnchor.UpperLeft, true);
            }
            else
            {
                precision.text = text;
                Place(value, at, MainSize, LabelWidth / 2, TextAnchor.UpperCenter, false);
                Place(precision, at + new Vector2(0, 1.05f * u), SmallSize, LabelWidth / 2, TextAnchor.UpperCenter, false);
            }
        }

        private void Center(int i, WindowDimension d)
        {
            var line = _sketch.Line(d, i < _session.Step && _pencil != d.Kind);
            Place(_values[i], Anchor(line), MainSize, LabelWidth / 2, TextAnchor.UpperCenter, line.Vertical);
        }

        // HTML: 1,15u à direita da coluna, no meio dela; ou 1,45u abaixo da linha.
        private Vector2 Anchor(SketchLine line)
        {
            var u = (float)_sketch.Unit;
            var mid = (line.From + line.To) / 2;
            return line.Vertical ? new Vector2((float)mid.x + 1.15f * u, (float)mid.y) : new Vector2((float)mid.x, (float)mid.y + 1.45f * u);
        }

        // Põe a linha de base do texto na âncora; o girado roda −90° em volta dela.
        private static void Place(Label label, Vector2 at, float size, float originX, TextAnchor align, bool rotated)
        {
            label.style.left = at.x - originX;
            label.style.top = at.y - Ascent * size;
            label.style.unityTextAlign = align;
            label.style.transformOrigin = new TransformOrigin(originX, Ascent * size);
            label.style.rotate = new Rotate(Angle.Degrees(rotated ? -90 : 0));
        }

        // HTML: NV.precTxt.
        private string Precision(DimensionKind kind, MeasureGrade grade)
        {
            if (kind == DimensionKind.Radius)
                return "\u00B1" + (grade == MeasureGrade.Exact ? 1 : grade == MeasureGrade.Good ? 2 : 4) + " cm";
            return "\u00B1" + (grade == MeasureGrade.Exact ? 0.5 : grade == MeasureGrade.Good ? 1 : 3).ToString("0.#", Culture()) + "%";
        }

        // HTML: NV.arcoNome.
        private string ArchName()
        {
            var arch = WindowSize.Of(_shape).Arch;
            return arch == ArchKind.None ? "" : Format(_archNames[(int)arch - 1], WindowDimensions.ArchRadius(_shape));
        }

        private static CultureInfo Culture() =>
            UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale?.Identifier.CultureInfo ?? CultureInfo.InvariantCulture;

        private static string Format(LocalizedString s, params object[] args) =>
            new LocalizedString(s.TableReference, s.TableEntryReference) { Arguments = args }.GetLocalizedString();

        private void Draw(MeshGenerationContext ctx)
        {
            if (_sketch == null || _session == null) return;
            var p = ctx.painter2D;
            var u = (float)_sketch.Unit;
            p.BeginPath();
            for (var i = 0; i < _sketch.Outline.Length; i++)
            {
                var v = V(_sketch.Outline[i]);
                if (i == 0) p.MoveTo(v);
                else p.LineTo(v);
            }
            p.ClosePath();
            p.fillColor = GlassFill;
            p.Fill();
            p.strokeColor = OutlineColor;
            p.lineWidth = u * 0.14f;
            p.lineJoin = LineJoin.Round;
            p.Stroke();
            if (_sketch.Arched) DrawSpringing(p, u);
            for (var i = 0; i < _session.Dimensions.Count; i++) DrawDimension(p, u, i);
        }

        // HTML: a corda da nascente, de imposta a imposta, com os dois blocos de pedra.
        private void DrawSpringing(Painter2D p, float u)
        {
            float left = (float)_sketch.Window.x, right = left + (float)_sketch.Window.z, y = (float)_sketch.SpringY;
            p.strokeColor = Pen;
            p.lineWidth = u * 0.07f;
            p.BeginPath();
            Dashed(p, new Vector2(left - u * 0.5f, y), new Vector2((float)_sketch.SpringEndX, y), u * 0.35f, u * 0.35f);
            p.Stroke();
            p.fillColor = Pen;
            foreach (var x in new[] { left, right })
            {
                p.BeginPath();
                p.MoveTo(new Vector2(x - u * 0.35f, y - u * 0.2f));
                p.LineTo(new Vector2(x + u * 0.35f, y - u * 0.2f));
                p.LineTo(new Vector2(x + u * 0.35f, y + u * 0.2f));
                p.LineTo(new Vector2(x - u * 0.35f, y + u * 0.2f));
                p.ClosePath();
                p.Fill();
            }
        }

        private void DrawDimension(Painter2D p, float u, int i)
        {
            var d = _session.Dimensions[i];
            var known = i < _session.Step && _pencil != d.Kind;
            var focus = !_session.Done && i == _session.Step;
            var line = _sketch.Line(d, known);
            Vector2 a = V(line.From), b = V(line.To);
            p.strokeColor = known ? Ink : focus ? Focus : Pen;
            p.lineWidth = u * (known || focus ? 0.11f : 0.08f);
            p.BeginPath();
            if (known) Segment(p, a, b);
            else Dashed(p, a, b, u * 0.5f, u * 0.4f);
            var tick = line.Vertical ? new Vector2(u * 0.4f, 0) : new Vector2(0, u * 0.4f);
            Segment(p, a - tick, a + tick);
            Segment(p, b - tick, b + tick);
            p.Stroke();
            if (!known || d.Kind != DimensionKind.Radius) return;
            // HTML: o X na ponta seca do compasso.
            p.lineWidth = u * 0.1f;
            p.BeginPath();
            Segment(p, b + new Vector2(-u, -u) * 0.4f, b + new Vector2(u, u) * 0.4f);
            Segment(p, b + new Vector2(u, -u) * 0.4f, b + new Vector2(-u, u) * 0.4f);
            p.Stroke();
        }

        private static Vector2 V(double2 v) => new Vector2((float)v.x, (float)v.y);

        private static void Segment(Painter2D p, Vector2 a, Vector2 b)
        {
            p.MoveTo(a);
            p.LineTo(b);
        }

        private static void Dashed(Painter2D p, Vector2 a, Vector2 b, float dash, float gap)
        {
            var length = Vector2.Distance(a, b);
            if (length <= 0) return;
            var dir = (b - a) / length;
            for (var t = 0f; t < length; t += dash + gap) Segment(p, a + dir * t, a + dir * Mathf.Min(t + dash, length));
        }
    }
}
