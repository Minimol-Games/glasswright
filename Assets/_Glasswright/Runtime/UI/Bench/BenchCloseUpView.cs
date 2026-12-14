using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Bench;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D08 · a peça contra a luz (F12; HTML: ws e ftq_etiquetaClose): o véu escuro sobre a mesa, o brilho quente em
    /// gradiente radial atrás da peça, a peça acesa, maior, girada e espelhada como na mesa, e a etiqueta do vidro
    /// embaixo. O palco de 1920 × 1080 px lógicos fica no centro do painel, na maior escala que cabe, como a mesa.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchCloseUpView : MonoBehaviour, IBenchCloseUp
    {
        private const string Hidden = "gw-escondido";
        private const int GlowSegments = 48;

        [SerializeField] private UIDocument _document;

        private VisualElement _root, _stage, _piece, _glow, _glowFill, _tag;
        private Image _art;
        private Label _tagText;
        private Vector2 _center, _size;

        /// <summary>Para os testes: a peça está à vista.</summary>
        public bool Shown => _stage != null && !_stage.ClassListContains(Hidden);

        /// <summary>Para os testes: o centro e o tamanho da peça, em px da tela lógica.</summary>
        public Rect PieceRect => new Rect(_center - _size / 2, _size);

        /// <summary>Para os testes: o texto da etiqueta à vista, ou null.</summary>
        public string LabelShown => _tag == null || _tag.ClassListContains(Hidden) ? null : _tagText.text;

        private void OnEnable()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _root = _document.rootVisualElement?.Q("luz-root");
            if (_root == null) return;
            _stage = _root.Q("luz-stage");
            _piece = _root.Q("luz-piece");
            _glow = _root.Q("luz-glow");
            _glowFill = _root.Q("luz-glow-fill");
            _art = _root.Q<Image>("luz-art");
            _art.scaleMode = ScaleMode.StretchToFill;
            _tag = _root.Q("luz-tag");
            _tagText = _root.Q<Label>("luz-tag-text");
            _glowFill.generateVisualContent += DrawGlow;
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            _tag.RegisterCallback<GeometryChangedEvent>(_ => PlaceTag());
        }

        private void OnDisable()
        {
            if (_glowFill != null) _glowFill.generateVisualContent -= DrawGlow;
        }

        /// <inheritdoc />
        public void Show(PieceThumb piece, Vector2 center, Vector2 size, int rotation, bool mirrored, string label)
        {
            if (_root == null) OnEnable();
            if (_root == null) return;
            if (piece.Texture == null)
            {
                Hide();
                return;
            }
            _stage.RemoveFromClassList(Hidden);
            var resized = _size != size;
            _center = center;
            _size = size;
            _piece.style.left = center.x;
            _piece.style.top = center.y;
            _piece.style.width = size.x;
            _piece.style.height = size.y;
            // HTML: o brilho num quadrado de 2,4 vezes a peça em volta do centro.
            _glow.style.left = -size.x * .7f;
            _glow.style.top = -size.y * .7f;
            _glow.style.width = size.x * (float)TableCloseUp.GlowBox;
            _glow.style.height = size.y * (float)TableCloseUp.GlowBox;
            if (resized) _glowFill.MarkDirtyRepaint();
            if (_art.image != piece.Texture) _art.image = piece.Texture;
            _art.uv = piece.Uv;
            // HTML: rotate(rot · π/2) e, no verso, scale(−1, 1), depois do brilho.
            _art.style.rotate = new Rotate(new Angle(rotation * 90, AngleUnit.Degree));
            _art.style.scale = new Scale(new Vector3(mirrored ? -1 : 1, 1, 1));
            _tag.EnableInClassList(Hidden, string.IsNullOrEmpty(label));
            if (string.IsNullOrEmpty(label)) return;
            if (_tagText.text != label) _tagText.text = label;
            PlaceTag();
        }

        /// <inheritdoc />
        public void Hide()
        {
            if (_root == null) OnEnable();
            if (_stage == null) return;
            _stage.AddToClassList(Hidden);
            _tag.AddToClassList(Hidden);
        }

        // HTML: ftq_etiquetaClose, y + max(w, h) · ,62 + 34, presa à tela pela largura medida.
        private void PlaceTag()
        {
            if (_tag == null || _tag.ClassListContains(Hidden)) return;
            var w = _tag.resolvedStyle.width;
            if (float.IsNaN(w) || w <= 0) w = (float)TableMagnifier.LabelPadding;
            var at = TableCloseUp.LabelCenter(new double2(_center.x, _center.y), _size.x, _size.y,
                math.max(0, w - TableMagnifier.LabelPadding));
            _tag.style.left = (float)at.x;
            _tag.style.top = (float)at.y;
        }

        // HTML: createRadialGradient(0, 0, 0, 0, 0, max(w, h) · ,8) com as paradas de TableCloseUp.Glow, no centro da
        // caixa. Anéis de cor por parada, interpolados pelos vértices; triângulos no sentido horário (y para baixo),
        // como o UI Toolkit desenha.
        private void DrawGlow(MeshGenerationContext ctx)
        {
            var box = _glowFill.contentRect;
            if (box.width <= 0 || box.height <= 0) return;
            var c = box.center;
            var radius = Mathf.Max(_size.x, _size.y) * (float)TableCloseUp.GlowRadius;
            var stops = TableCloseUp.Glow;
            var rings = stops.Length;
            var mesh = ctx.Allocate(1 + (rings - 1) * GlowSegments, GlowSegments * 3 + (rings - 2) * GlowSegments * 6);
            mesh.SetNextVertex(new Vertex { position = new Vector3(c.x, c.y, Vertex.nearZ), tint = Color(stops[0].rgba) });
            for (var r = 1; r < rings; r++)
            {
                var rr = radius * (float)stops[r].at;
                var tint = Color(stops[r].rgba);
                for (var k = 0; k < GlowSegments; k++)
                {
                    var a = k * Mathf.PI * 2 / GlowSegments;
                    mesh.SetNextVertex(new Vertex
                    {
                        position = new Vector3(c.x + Mathf.Cos(a) * rr, c.y + Mathf.Sin(a) * rr, Vertex.nearZ),
                        tint = tint,
                    });
                }
            }
            for (var k = 0; k < GlowSegments; k++)
            {
                var n = (k + 1) % GlowSegments;
                mesh.SetNextIndex(0);
                mesh.SetNextIndex((ushort)(1 + k));
                mesh.SetNextIndex((ushort)(1 + n));
            }
            for (var r = 1; r < rings - 1; r++)
            {
                var inner = 1 + (r - 1) * GlowSegments;
                var outer = inner + GlowSegments;
                for (var k = 0; k < GlowSegments; k++)
                {
                    var n = (k + 1) % GlowSegments;
                    mesh.SetNextIndex((ushort)(inner + k));
                    mesh.SetNextIndex((ushort)(outer + n));
                    mesh.SetNextIndex((ushort)(inner + n));
                    mesh.SetNextIndex((ushort)(inner + k));
                    mesh.SetNextIndex((ushort)(outer + k));
                    mesh.SetNextIndex((ushort)(outer + n));
                }
            }
        }

        private static Color32 Color(double4 rgba) =>
            new Color32((byte)rgba.x, (byte)rgba.y, (byte)rgba.z, (byte)math.floor(rgba.w * 255 + .5));

        // A tela de 1920 × 1080 no centro do painel, na maior escala que cabe (como a mesa).
        private void Fit()
        {
            var size = _root.layout.size;
            if (size.x <= 0 || size.y <= 0) return;
            var s = Mathf.Min(size.x / 1920f, size.y / 1080f);
            _stage.style.scale = new Scale(new Vector3(s, s, 1));
            _stage.style.left = (size.x - 1920 * s) / 2;
            _stage.style.top = (size.y - 1080 * s) / 2;
        }
    }
}
