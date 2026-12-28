using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C01 · a folha do calendário da loja: mês, número do dia e dia da semana num painel de 256 × 320. O canto da folha
    /// levanta enquanto nada está pendente. HTML: ge.calT.
    /// </summary>
    public sealed class CalendarPaperView : MonoBehaviour
    {
        private const int CanvasWidth = 256;
        private const int CanvasHeight = 320;

        // HTML: #cfc5ad por baixo e #fffaf0 na dobra.
        private static readonly Color UnderTheFold = new Color32(207, 197, 173, 255);
        private static readonly Color Fold = new Color32(255, 250, 240, 255);

        [SerializeField] private UIDocument _document;

        [Tooltip("A face da folha.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("Pixels da textura por pixel do canvas do HTML.")]
        [SerializeField, Range(1f, 3f)] private float _pixelRatio = 2f;

        private PaperTexture _paperTexture;
        private string _month = "", _day = "", _weekday = "";

        /// <summary>O canto da folha está levantado.</summary>
        public bool Lifted { get; private set; }

        public RenderTexture Texture => _paperTexture?.Texture;

        /// <summary>O que está escrito na folha (testes), separado por "|".</summary>
        internal string Shown
        {
            get
            {
                var root = _document.rootVisualElement;
                return root.Q<Label>("folha-mes").text + "|" + root.Q<Label>("folha-dia").text + "|"
                    + root.Q<Label>("folha-semana").text;
            }
        }

        private void Awake()
        {
            if (_document.panelSettings == null) return;
            _paperTexture = new PaperTexture(_document, _sheet, CanvasWidth, CanvasHeight, _pixelRatio, "CalendarPaper");
        }

        // O painel é refeito quando o cômodo volta a ser ligado.
        private void OnEnable()
        {
            var fold = _document.rootVisualElement?.Q("folha-dobra");
            if (fold != null) fold.generateVisualContent += DrawFold;
            Fill();
        }

        private void OnDestroy() => _paperTexture?.Release();

        /// <summary>Escreve a folha do dia.</summary>
        public void Show(string month, string day, string weekday, bool lifted)
        {
            _month = month;
            _day = day;
            _weekday = weekday;
            Lifted = lifted;
            Fill();
        }

        private void Fill()
        {
            var root = _document.rootVisualElement;
            if (root == null) return;
            root.Q<Label>("folha-mes").text = _month;
            root.Q<Label>("folha-dia").text = _day;
            root.Q<Label>("folha-semana").text = _weekday;
            root.Q("folha-dobra").MarkDirtyRepaint();
        }

        private void DrawFold(MeshGenerationContext context)
        {
            if (!Lifted) return;
            var p = context.painter2D;
            Triangle(p, UnderTheFold, new Vector2(256, 320), new Vector2(196, 320), new Vector2(256, 252));
            Triangle(p, Fold, new Vector2(196, 320), new Vector2(256, 252), new Vector2(214, 296));
        }

        private static void Triangle(Painter2D p, Color color, Vector2 a, Vector2 b, Vector2 c)
        {
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(a);
            p.LineTo(b);
            p.LineTo(c);
            p.ClosePath();
            p.Fill();
        }
    }
}
