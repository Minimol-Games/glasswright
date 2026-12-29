using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C13 · o papel de escala no carrinho de peças: a silhueta do vão ao lado de uma pessoa de 1,70 m, com a medida e o
    /// número de painéis. HTML: bf, 620 × 300.
    /// </summary>
    public sealed class WindowScalePaperView : MonoBehaviour
    {
        private const int Width = 620;
        private const int Height = 300;

        // HTML: a = t − 22; s = (t − 52) / 2,1 px por metro; r = 26.
        private const float Ground = Height - 22;
        private const float Meter = (Height - 52) / 2.1f;
        private const float Left = 26;

        private static readonly Color Floor = new Color32(0xb9, 0xb3, 0xa6, 255);
        private static readonly Color Opening = new Color32(0xdc, 0xd5, 0xc6, 255);
        private static readonly Color Frame = new Color32(0x3c, 0x38, 0x33, 255);
        private static readonly Color Person = new Color32(0x4a, 0x45, 0x3f, 255);

        [SerializeField] private UIDocument _document;

        [Tooltip("A folha no carrinho.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("Pixels da textura por pixel do canvas do HTML.")]
        [SerializeField, Range(1f, 3f)] private float _pixelRatio = 1f;

        [Tooltip("\"← 1,70 m\"")]
        [SerializeField] private LocalizedString _person;

        private PaperTexture _paperTexture;
        private CartoonPage _page;

        /// <summary>As três linhas da folha, por "|" (testes).</summary>
        internal string Shown => Root.Q<Label>("escala-medida").text + "|" + Root.Q<Label>("escala-pessoa").text + "|"
            + Root.Q<Label>("escala-paineis").text;

        private VisualElement Root => _document.rootVisualElement;

        private void Awake()
        {
            if (_document.panelSettings != null)
                _paperTexture = new PaperTexture(_document, _sheet, Width, Height, _pixelRatio, "WindowScalePaper");
        }

        // O painel é refeito quando a oficina volta a ser ligada.
        private void OnEnable()
        {
            if (Root == null) return;
            Root.Q("escala-tinta").generateVisualContent += Draw;
            Fill();
        }

        private void OnDestroy() => _paperTexture?.Release();

        public void Show(CartoonPage page)
        {
            _page = page;
            Fill();
        }

        private float PersonX => Left + (_page.Meters.x + 0.36f) * Meter;

        private void Fill()
        {
            if (Root == null || _page == null) return;
            Write("escala-medida", _page.Size);
            Write("escala-pessoa", _person.GetLocalizedString());
            Write("escala-paineis", _page.PanelCount);
            Root.Q("escala-tinta").MarkDirtyRepaint();
        }

        private void Write(string label, string text)
        {
            var target = Root.Q<Label>(label);
            target.text = text;
            target.style.left = PersonX + 0.36f * Meter;
        }

        private void Draw(MeshGenerationContext context)
        {
            if (_page == null) return;
            var p = context.painter2D;
            Fill(p, Floor, 14, Ground, Width * 0.47f, 3);

            float w = _page.Meters.x * Meter, h = _page.Meters.y * Meter;
            p.fillColor = Opening;
            p.strokeColor = Frame;
            p.lineWidth = 5;
            p.BeginPath();
            for (var i = 0; i < _page.Silhouette.Count; i++)
            {
                var at = _page.Silhouette[i] / _page.WindowSize;
                var point = new Vector2(Left + at.x * w, Ground - h + at.y * h);
                if (i == 0) p.MoveTo(point);
                else p.LineTo(point);
            }
            p.ClosePath();
            p.Fill();
            p.Stroke();
            p.lineWidth = 3;
            for (var i = 1; i < _page.Panels; i++)
            {
                var y = Ground - h * i / _page.Panels;
                p.BeginPath();
                p.MoveTo(new Vector2(Left, y));
                p.LineTo(new Vector2(Left + w, y));
                p.Stroke();
            }

            // A pessoa de 1,70 m: cabeça, tronco e pernas.
            var x = PersonX;
            var top = Ground - 1.7f * Meter;
            p.fillColor = Person;
            p.BeginPath();
            p.Arc(new Vector2(x, top + 0.11f * Meter), 0.11f * Meter, 0, 360);
            p.Fill();
            Fill(p, Person, x - 0.2f * Meter, top + 0.25f * Meter, 0.4f * Meter, 0.62f * Meter);
            Fill(p, Person, x - 0.17f * Meter, Ground - 0.85f * Meter, 0.14f * Meter, 0.85f * Meter);
            Fill(p, Person, x + 0.03f * Meter, Ground - 0.85f * Meter, 0.14f * Meter, 0.85f * Meter);
        }

        private static void Fill(Painter2D p, Color color, float x, float y, float w, float h)
        {
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(new Vector2(x, y));
            p.LineTo(new Vector2(x + w, y));
            p.LineTo(new Vector2(x + w, y + h));
            p.LineTo(new Vector2(x, y + h));
            p.ClosePath();
            p.Fill();
        }
    }
}
