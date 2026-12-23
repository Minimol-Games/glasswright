using Glasswright.Core.House;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C11 · o papel que vem junto da carta de encomenda na mesa do correio: um painel de UI Toolkit de 300 × 390 (o
    /// canvas AC do HTML) desenhado numa textura, com o bilhete do Davy ou o esboço da janela com as medidas em
    /// branco. HTML: drawDavy, drawSketch.
    /// </summary>
    public sealed class AttachmentPaperView : MonoBehaviour
    {
        // HTML: o canvas AC = en(300, 390).
        internal const int CanvasWidth = 300;
        internal const int CanvasHeight = 390;

        // HTML: drawDavy, as pautas e o rosto em #3B4A7A.
        private static readonly Color DavyRule = new Color(90 / 255f, 120 / 255f, 170 / 255f, 0.35f);
        private static readonly Color DavyInk = new Color(59 / 255f, 74 / 255f, 122 / 255f);

        // HTML: drawSketch, o traço #5A554D.
        private static readonly Color SketchInk = new Color(90 / 255f, 85 / 255f, 77 / 255f);

        // Da linha de base ao topo da caixa do Label, para a Cormorant bold a 24 px.
        private const float SketchAscent = 22;
        private const float SketchLabelWidth = 280;

        [SerializeField] private UIDocument _document;

        [Tooltip("A face de cima do papel, que recebe a textura.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("Pixels da textura por pixel do canvas do HTML.")]
        [SerializeField, Range(1f, 3f)] private float _pixelRatio = 2f;

        private PaperTexture _paperTexture;
        private VisualElement _root;
        private VisualElement _davy;
        private VisualElement _sketch;
        private Label _davyLine1;
        private Label _davyLine2;
        private Label _davyCaption;
        private Label _sketchTitle;
        private Label _sketchWidth;
        private Label _sketchHeight;
        private LetterAttachment _kind;
        private string[] _texts = new string[0];
        private Vector2[] _outline = new Vector2[0];
        private Rect _window;

        /// <summary>O papel mostrado.</summary>
        public LetterAttachment Kind => _kind;

        /// <summary>A textura com o papel desenhado.</summary>
        public RenderTexture Texture => _paperTexture?.Texture;

        /// <summary>Os textos do papel na tela, para os testes, separados por "|".</summary>
        public string Text => _root == null ? "" : _kind switch
        {
            LetterAttachment.DavyNote => _davyLine1.text + "|" + _davyLine2.text + "|" + _davyCaption.text,
            LetterAttachment.Sketch => _sketchTitle.text,
            _ => "",
        };

        private void Awake()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            if (_document.panelSettings == null) return;
            _paperTexture = new PaperTexture(_document, _sheet, CanvasWidth, CanvasHeight, _pixelRatio, "AttachmentPaper");
        }

        private void OnEnable()
        {
            var root = _document.rootVisualElement;
            _root = root.Q("anexo");
            _davy = root.Q("anexo-davy");
            _sketch = root.Q("anexo-esboco");
            _davyLine1 = root.Q<Label>("anexo-davy-1");
            _davyLine2 = root.Q<Label>("anexo-davy-2");
            _davyCaption = root.Q<Label>("anexo-davy-legenda");
            _sketchTitle = root.Q<Label>("anexo-esboco-titulo");
            _sketchWidth = root.Q<Label>("anexo-esboco-largura");
            _sketchHeight = root.Q<Label>("anexo-esboco-altura");
            _davy.generateVisualContent += DrawDavy;
            _sketch.generateVisualContent += DrawSketch;
            Fill();
        }

        private void OnDisable()
        {
            if (_davy != null) _davy.generateVisualContent -= DrawDavy;
            if (_sketch != null) _sketch.generateVisualContent -= DrawSketch;
        }

        private void OnDestroy() => _paperTexture?.Release();

        /// <summary>O bilhete do Davy: as duas linhas ("Desculpa", "pela bola.") e a legenda. HTML: drawDavy.</summary>
        public void ShowDavyNote(string line1, string line2, string caption)
        {
            _kind = LetterAttachment.DavyNote;
            _texts = new[] { line1 ?? "", line2 ?? "", caption ?? "" };
            if (_root != null) Fill();
        }

        /// <summary>
        /// O esboço da janela: a silhueta do vitral (em pixels do desenho, y para baixo), o título e as cotas com "?".
        /// HTML: drawSketch.
        /// </summary>
        public void ShowSketch(string title, double2[] silhouette, double width, double height)
        {
            _kind = LetterAttachment.Sketch;
            _texts = new[] { title ?? "" };
            // HTML: s = min((W − 110)/v.W, (H − 130)/v.H), ox = (W − v.W·s)/2 + 10, oy = 70.
            var s = (float)math.min((CanvasWidth - 110) / width, (CanvasHeight - 130) / height);
            var w = (float)width * s;
            var h = (float)height * s;
            _window = new Rect((CanvasWidth - w) / 2 + 10, 70, w, h);
            _outline = new Vector2[silhouette?.Length ?? 0];
            for (var i = 0; i < _outline.Length; i++)
                _outline[i] = new Vector2(_window.x + (float)silhouette[i].x * s, _window.y + (float)silhouette[i].y * s);
            if (_root != null) Fill();
        }

        private void Fill()
        {
            _root.EnableInClassList("gw-anexo--davy", _kind == LetterAttachment.DavyNote);
            _root.EnableInClassList("gw-anexo--esboco", _kind == LetterAttachment.Sketch);
            if (_kind == LetterAttachment.DavyNote)
            {
                _davyLine1.text = _texts[0];
                _davyLine2.text = _texts[1];
                _davyCaption.text = _texts[2];
                _davy.MarkDirtyRepaint();
            }
            else if (_kind == LetterAttachment.Sketch)
            {
                _sketchTitle.text = _texts[0];
                // HTML: o título em (W/2, 40); "? cm" em (centro, oy + H·s + 46); "?" em (ox − 38, oy + H·s/2).
                Place(_sketchTitle, CanvasWidth / 2f, 40);
                Place(_sketchWidth, _window.center.x, _window.yMax + 46);
                Place(_sketchHeight, _window.x - 38, _window.y + _window.height / 2);
                _sketch.MarkDirtyRepaint();
            }
        }

        private static void Place(Label label, float centreX, float baseline)
        {
            label.style.left = centreX - SketchLabelWidth / 2;
            label.style.top = baseline - SketchAscent;
        }

        // HTML: drawDavy, pautas de 2 px de x = 14 a W − 14 a cada 34 px desde 60; o rosto: círculo de raio 30 em
        // (W − 70, H − 70) e o sorriso de (W − 98, H − 78) por (W − 70, H − 40) até (W − 42, H − 78), traço de 3 px.
        private static void DrawDavy(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.strokeColor = DavyRule;
            p.lineWidth = 2;
            p.BeginPath();
            for (var y = 60f; y < CanvasHeight; y += 34)
            {
                p.MoveTo(new Vector2(14, y));
                p.LineTo(new Vector2(CanvasWidth - 14, y));
            }
            p.Stroke();
            p.strokeColor = DavyInk;
            p.lineWidth = 3;
            p.BeginPath();
            p.Arc(new Vector2(CanvasWidth - 70, CanvasHeight - 70), 30, Angle.Degrees(0), Angle.Degrees(360));
            p.Stroke();
            p.BeginPath();
            p.MoveTo(new Vector2(CanvasWidth - 98, CanvasHeight - 78));
            p.QuadraticCurveTo(new Vector2(CanvasWidth - 70, CanvasHeight - 40), new Vector2(CanvasWidth - 42, CanvasHeight - 78));
            p.Stroke();
        }

        // HTML: drawSketch, a silhueta em 4 px, as linhas do meio (vertical e a 55% da altura) em 2 px e as cotas
        // tracejadas [6, 6]: embaixo em oy + H·s + 18 e à esquerda em ox − 22.
        private void DrawSketch(MeshGenerationContext ctx)
        {
            if (_outline.Length < 2) return;
            var p = ctx.painter2D;
            p.strokeColor = SketchInk;
            p.lineWidth = 4;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(_outline[0]);
            for (var i = 1; i < _outline.Length; i++) p.LineTo(_outline[i]);
            p.ClosePath();
            p.Stroke();
            var r = _window;
            p.lineWidth = 2;
            p.BeginPath();
            p.MoveTo(new Vector2(r.center.x, r.yMin));
            p.LineTo(new Vector2(r.center.x, r.yMax));
            p.MoveTo(new Vector2(r.xMin, r.y + r.height * 0.55f));
            p.LineTo(new Vector2(r.xMax, r.y + r.height * 0.55f));
            p.Stroke();
            p.BeginPath();
            Dash(p, new Vector2(r.xMin, r.yMax + 18), new Vector2(r.xMax, r.yMax + 18));
            Dash(p, new Vector2(r.xMin - 22, r.yMin), new Vector2(r.xMin - 22, r.yMax));
            p.Stroke();
        }

        private static void Dash(Painter2D p, Vector2 a, Vector2 b)
        {
            var len = Vector2.Distance(a, b);
            var dir = (b - a) / len;
            for (var t = 0f; t < len; t += 12)
            {
                p.MoveTo(a + dir * t);
                p.LineTo(a + dir * Mathf.Min(t + 6, len));
            }
        }
    }
}
