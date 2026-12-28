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

        private const float MainSize = 35, SmallSize = 25, LabelWidth = 300;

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
            _springLabel.style.top = (float)sketch.SpringY - u * 0.4f - DimensionInk.Ascent * SmallSize;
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
                : Format(grade == MeasureGrade.Exact ? _exactSeal : _goodSeal, DimensionInk.Precision(kind, grade, Culture()))).ToUpper(Culture());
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
            DimensionInk.Write(_sketch, d, true, value, precision, DimensionInk.Precision(d.Kind, grade.Value, Culture()),
                MainSize, SmallSize, LabelWidth);
        }

        private void Center(int i, WindowDimension d) => DimensionInk.Write(_sketch, d, i < _session.Step && _pencil != d.Kind,
            _values[i], _precisions[i], null, MainSize, SmallSize, LabelWidth);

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
                var v = DimensionInk.V(_sketch.Outline[i]);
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
            if (_sketch.Arched) DimensionInk.DrawSpringing(p, _sketch);
            for (var i = 0; i < _session.Dimensions.Count; i++)
            {
                var d = _session.Dimensions[i];
                DimensionInk.DrawDimension(p, _sketch, d, i < _session.Step && _pencil != d.Kind, !_session.Done && i == _session.Step);
            }
        }
    }
}
