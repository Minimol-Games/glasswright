using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C13 · o cartão 1:1 sobre a mesa de montagem: o vitral a lápis, em cores onde a peça já está no lugar, os cortes dos
    /// painéis em tracejado e a medida no pé. HTML: r.cartT e NV.cartProgress.
    /// </summary>
    public sealed class CartoonPaperView : MonoBehaviour
    {
        // HTML: pw = 492 para a largura do vitral mais 14 cm; a altura segue a do vitral, e a do mais alto (B05) é 949.
        private const int Width = 492;
        private const int MaxHeight = 960;
        private const float SheetMargin = 0.07f;
        private const float Dash = 10, Gap = 7;

        private static readonly Color Ink = new Color32(0x6a, 0x65, 0x5c, 255);

        [SerializeField] private UIDocument _document;

        [Tooltip("A folha na mesa.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("Pixels da textura por pixel do canvas do HTML.")]
        [SerializeField, Range(1f, 3f)] private float _pixelRatio = 2f;

        [Tooltip("O vitral a lápis (HTML: grayscale(1) brightness(2.6) contrast(3)).")]
        [SerializeField] private Material _artFilter;

        [Tooltip("222e0ad8: \"cartão 1:1 · {0} · {1}\"")]
        [SerializeField] private LocalizedString _caption;

        private PaperTexture _paperTexture;
        private CartoonPage _page;
        private Rect _art;

        /// <summary>O filtro do desenho a lápis, para quem o prepara.</summary>
        public Material ArtFilter => _artFilter;

        public RenderTexture Texture => _paperTexture?.Texture;

        /// <summary>O que está no cartão (testes).</summary>
        internal CartoonPage Page => _page;

        internal string Caption => Root.Q<Label>("cartao-medida").text;

        private VisualElement Root => _document.rootVisualElement;

        /// <summary>A parte da altura da textura que o cartão de um vitral desse tamanho ocupa.</summary>
        public static float UsedHeight(Vector2 meters) => SheetHeight(meters) / MaxHeight;

        // HTML: Math.round((pw · (h + 0,14)) / (w + 0,14)).
        private static float SheetHeight(Vector2 meters) =>
            Mathf.Floor(Width * (meters.y + SheetMargin * 2) / (meters.x + SheetMargin * 2) + 0.5f);

        private void Awake()
        {
            if (_document.panelSettings != null)
                _paperTexture = new PaperTexture(_document, _sheet, Width, MaxHeight, _pixelRatio, "CartoonPaper");
        }

        // O painel é refeito quando a oficina volta a ser ligada.
        private void OnEnable()
        {
            if (Root == null) return;
            Root.Q("cartao-cor").generateVisualContent += DrawPlaced;
            Root.Q("cartao-tinta").generateVisualContent += DrawCuts;
            Fill();
        }

        private void OnDestroy() => _paperTexture?.Release();

        /// <summary>Desenha o cartão de um vitral.</summary>
        public void Show(CartoonPage page)
        {
            _page = page;
            Fill();
        }

        private void Fill()
        {
            if (Root == null || _page == null) return;
            var height = SheetHeight(_page.Meters);
            var inset = Mathf.Floor(Width * SheetMargin / (_page.Meters.x + SheetMargin * 2) + 0.5f);
            _art = new Rect(inset, inset, Width - 2 * inset, height - 2 * inset);
            Root.Q("cartao").style.height = height;
            var sketch = Root.Q("cartao-vitral");
            sketch.style.backgroundImage = _page.Sketch != null ? Background.FromRenderTexture(_page.Sketch) : new StyleBackground();
            sketch.style.left = _art.x;
            sketch.style.top = _art.y;
            sketch.style.width = _art.width;
            sketch.style.height = _art.height;
            var caption = Root.Q<Label>("cartao-medida");
            caption.style.left = inset + 4;
            caption.text = string.Format(_caption.GetLocalizedString(), _page.Size, _page.PanelCount);
            Root.Q("cartao-cor").MarkDirtyRepaint();
            Root.Q("cartao-tinta").MarkDirtyRepaint();
        }

        private void DrawPlaced(MeshGenerationContext context)
        {
            if (_page == null || _page.Color == null) return;
            var size = _page.WindowSize;
            foreach (var piece in _page.Placed)
            {
                if (piece.Triangles.Length == 0) continue;
                var mesh = context.Allocate(piece.Vertices.Length, piece.Triangles.Length, _page.Color);
                foreach (var v in piece.Vertices)
                {
                    float u = (float)v.x / size.x, down = (float)v.y / size.y;
                    mesh.SetNextVertex(new Vertex
                    {
                        position = new Vector3(_art.x + u * _art.width, _art.y + down * _art.height, Vertex.nearZ),
                        tint = UnityEngine.Color.white,
                        uv = new Vector2(u, 1 - down),
                    });
                }
                for (var i = 0; i < piece.Triangles.Length; i += 3)
                {
                    int a = piece.Triangles[i], b = piece.Triangles[i + 1], c = piece.Triangles[i + 2];
                    var ab = piece.Vertices[b] - piece.Vertices[a];
                    var ac = piece.Vertices[c] - piece.Vertices[a];
                    // O UI Toolkit só desenha triângulos no sentido horário.
                    if (ab.x * ac.y - ab.y * ac.x < 0) (b, c) = (c, b);
                    mesh.SetNextIndex((ushort)a);
                    mesh.SetNextIndex((ushort)b);
                    mesh.SetNextIndex((ushort)c);
                }
            }
        }

        // HTML: setLineDash([10, 7]), 2 px, de 4 a 488, na emenda de cada painel.
        private void DrawCuts(MeshGenerationContext context)
        {
            if (_page == null) return;
            var p = context.painter2D;
            p.strokeColor = Ink;
            p.lineWidth = 2;
            p.BeginPath();
            for (var i = 1; i < _page.Panels; i++)
            {
                var y = _art.yMax - _art.height * i / _page.Panels;
                for (var x = 4f; x < Width - 4; x += Dash + Gap)
                {
                    p.MoveTo(new Vector2(x, y));
                    p.LineTo(new Vector2(Mathf.Min(x + Dash, Width - 4), y));
                }
            }
            p.Stroke();
        }
    }
}
