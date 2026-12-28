using System.Globalization;
using Glasswright.Core.House;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C01 · o desenho da encomenda na prancheta do balcão, num painel de 380 × 500: o vitral desbotado, as cotas, a figura
    /// de 1,70 m e a linha da medida. HTML: O0 (ge.vidiT).
    /// </summary>
    public sealed class OrderDrawingPaperView : MonoBehaviour
    {
        private const string HiddenClass = "gw-desenho--oculto";
        private const string MissingClass = "gw-desenho-cota--falta";
        private const string PendingClass = "gw-desenho-medida--falta";
        private const string UnknownSize = "? \u00D7 ?";
        private const int LabelCount = 4;

        // HTML: 1,3u e 0,9u (21 e 14 px) em Georgia; 10% a mais em Cormorant Garamond.
        private const float MainSize = 23, SmallSize = 15.5f, LabelWidth = 200;

        private static readonly Color Person = new Color(74 / 255f, 68 / 255f, 58 / 255f, 0.55f);

        [SerializeField] private UIDocument _document;

        [Tooltip("A face da folha.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("Pixels da textura por pixel do canvas do HTML.")]
        [SerializeField, Range(1f, 3f)] private float _pixelRatio = 2f;

        [Tooltip("Desbota a arte do vitral (HTML: grayscale(0.82) brightness(1.25) contrast(0.7)).")]
        [SerializeField] private Material _artFilter;

        [Tooltip("571b2b37: \"Desenho da encomenda\"")]
        [SerializeField] private LocalizedString _title;

        [Tooltip("bf2c2a97: \"Nenhum desenho por enquanto\"")]
        [SerializeField] private LocalizedString _empty;

        [Tooltip("86b9cce2: \"escala 1:10 · {0} · falta medir\"")]
        [SerializeField] private LocalizedString _toMeasure;

        [Tooltip("8c5ae532: \"{0} · medida enviada por {1}\"")]
        [SerializeField] private LocalizedString _sentBy;

        [Tooltip("ce4a3f40: \"{0} · medido em {1}\"")]
        [SerializeField] private LocalizedString _measuredOn;

        [Tooltip("\"nascente\"")]
        [SerializeField] private LocalizedString _springing;

        private PaperTexture _paperTexture;
        private OrderDrawingPage _page;

        /// <summary>O filtro da arte do vitral, para quem a desenha.</summary>
        public Material ArtFilter => _artFilter;

        public RenderTexture Texture => _paperTexture?.Texture;

        /// <summary>O que se lê na folha (testes): sem encomenda, só o aviso; com ela, título, cotas e medida, por "|".</summary>
        internal string Shown
        {
            get
            {
                if (_page == null) return Text("desenho-vazio");
                var text = Text("desenho-encomenda");
                for (var i = 0; i < _page.Sketch.Dimensions.Count; i++)
                {
                    text += "|" + Text("desenho-cota-" + i);
                    if (Root.Q("desenho-precisao-" + i).style.display == DisplayStyle.Flex) text += " " + Text("desenho-precisao-" + i);
                }
                return text + "|" + Text("desenho-medida");
            }
        }

        private VisualElement Root => _document.rootVisualElement;

        private void Awake()
        {
            if (_document.panelSettings == null) return;
            _paperTexture = new PaperTexture(_document, _sheet, (int)OrderDrawingSketch.Width, (int)OrderDrawingSketch.Height, _pixelRatio,
                "OrderDrawingPaper");
        }

        // O painel é refeito quando o cômodo volta a ser ligado.
        private void OnEnable()
        {
            if (Root == null) return;
            Root.Q("desenho-tinta").generateVisualContent += Draw;
            Fill();
        }

        private void OnDestroy() => _paperTexture?.Release();

        /// <summary>Põe um desenho na prancheta; null a deixa vazia.</summary>
        public void Show(OrderDrawingPage page)
        {
            _page = page;
            Fill();
        }

        private string Text(string label) => Root.Q<Label>(label).text;

        private void Fill()
        {
            if (Root == null) return;
            Root.Q<Label>("desenho-titulo").text = _title.GetLocalizedString();
            Root.Q<Label>("desenho-vazio").text = _empty.GetLocalizedString();
            Root.Q("desenho-vazio").EnableInClassList(HiddenClass, _page != null);
            Root.Q("desenho-folha").EnableInClassList(HiddenClass, _page == null);
            if (_page == null) return;

            var lines = _page.Sketch.Lines;
            var art = Root.Q("desenho-vitral");
            art.style.backgroundImage = _page.Art is RenderTexture made ? Background.FromRenderTexture(made) : new StyleBackground();
            art.style.left = (float)lines.Window.x;
            art.style.top = (float)lines.Window.y;
            art.style.width = (float)lines.Window.z;
            art.style.height = (float)lines.Window.w;

            var spring = Root.Q<Label>("desenho-nascente");
            spring.EnableInClassList(HiddenClass, !lines.Arched);
            spring.text = _springing.GetLocalizedString();
            var u = (float)lines.Unit;
            spring.style.left = (float)lines.Window.x + u * 0.5f;
            spring.style.top = (float)lines.SpringY - u * 0.4f - DimensionInk.Ascent * SmallSize;

            for (var i = 0; i < LabelCount; i++) WriteDimension(i);
            Root.Q<Label>("desenho-encomenda").text = _page.Title;
            var size = Root.Q<Label>("desenho-medida");
            size.EnableInClassList(PendingClass, _page.NotMeasured);
            size.text = _page.NotMeasured ? Format(_toMeasure, UnknownSize)
                : _page.ByLetter ? Format(_sentBy, _page.Size, _page.Client)
                : Format(_measuredOn, _page.Size, _page.MeasuredOn);
            Root.Q("desenho-tinta").MarkDirtyRepaint();
        }

        private void WriteDimension(int i)
        {
            var value = Root.Q<Label>("desenho-cota-" + i);
            var precision = Root.Q<Label>("desenho-precisao-" + i);
            var used = i < _page.Sketch.Dimensions.Count;
            value.EnableInClassList(HiddenClass, !used);
            precision.style.display = DisplayStyle.None;
            if (!used) return;
            var d = _page.Sketch.Dimensions[i];
            var known = !_page.NotMeasured;
            value.EnableInClassList(MissingClass, !known);
            value.text = known ? d.Real + " cm" : "?";
            string text = null;
            if (known && !_page.ByLetter && _page.Grades != null && _page.Grades.TryGetValue(MeasureSession.KeyOf(d.Kind), out var grade))
                text = DimensionInk.Precision(d.Kind, grade, Culture());
            DimensionInk.Write(_page.Sketch.Lines, d, known, value, precision, text, MainSize, SmallSize, LabelWidth);
        }

        private void Draw(MeshGenerationContext context)
        {
            if (_page == null) return;
            var p = context.painter2D;
            if (_page.Sketch.Lines.Arched) DimensionInk.DrawSpringing(p, _page.Sketch.Lines);
            foreach (var d in _page.Sketch.Dimensions) DimensionInk.DrawDimension(p, _page.Sketch.Lines, d, !_page.NotMeasured, false);
            if (!_page.NotMeasured && _page.Sketch.FigureHeight > 0) DrawPerson(p);
        }

        // HTML: a figura de 1,70 m só aparece depois da medida: cabeça, tronco e pernas.
        private void DrawPerson(Painter2D p)
        {
            float h = (float)_page.Sketch.FigureHeight, x = (float)_page.Sketch.FigureX, floor = (float)_page.Sketch.FigureBase;
            p.fillColor = Person;
            p.BeginPath();
            p.Arc(new Vector2(x, floor - h * 0.93f), h * 0.07f, 0, 360);
            p.Fill();
            Box(p, x - h * 0.09f, floor - h * 0.84f, h * 0.18f, h * 0.46f);
            Box(p, x - h * 0.07f, floor - h * 0.38f, h * 0.055f, h * 0.38f);
            Box(p, x + h * 0.015f, floor - h * 0.38f, h * 0.055f, h * 0.38f);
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

        private static CultureInfo Culture() =>
            LocalizationSettings.SelectedLocale?.Identifier.CultureInfo ?? CultureInfo.InvariantCulture;

        private static string Format(LocalizedString s, params object[] args) =>
            new LocalizedString(s.TableReference, s.TableEntryReference) { Arguments = args }.GetLocalizedString();
    }
}
