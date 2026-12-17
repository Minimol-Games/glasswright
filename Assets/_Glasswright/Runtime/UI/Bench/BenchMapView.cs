using System;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Bench;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D11 · a seta da rolagem pela borda e o mapa da mesa grande (HTML: ftq_setaBorda e ftq_mapa). A seta é o triângulo
    /// creme de contorno marrom, girado para onde a mesa anda; o mapa é o canvas de 280 × 180 mostrado a 140 × 90, com
    /// o fundo escuro, o tabuleiro, o âmbar do progresso, as peças soltas e o retângulo dourado da tela. Clicar ou
    /// arrastar no mapa avisa o ponto. O palco de 1920 × 1080 px lógicos fica no centro do painel, como a mesa.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchMapView : MonoBehaviour, IBenchMap
    {
        private const string Hidden = "gw-escondido";
        private const float CanvasScale = .5f; // HTML: canvas de 280 × 180 em 140 × 90 px

        // HTML: as cores do ftq_mapa e do SVG da seta.
        private static readonly Color Background = new Color(24 / 255f, 18 / 255f, 14 / 255f, .82f);
        private static readonly Color BoardColor = new Color(246 / 255f, 232 / 255f, 206 / 255f, .92f);
        private static readonly Color GlowColor = new Color(232 / 255f, 184 / 255f, 96 / 255f);
        private static readonly Color PieceColor = new Color(214 / 255f, 226 / 255f, 236 / 255f, .85f);
        private static readonly Color ViewColor = new Color32(0xF0, 0xC4, 0x6A, 0xFF);
        private static readonly Color ArrowFill = new Color32(0xF3, 0xE3, 0xC3, 0xFF);
        private static readonly Color ArrowStroke = new Color32(0x6B, 0x4A, 0x2E, 0xFF);

        [SerializeField] private UIDocument _document;

        private VisualElement _root, _stage, _arrow, _map;
        private MinimapPicture _picture;
        private bool _dragging;

        /// <inheritdoc />
        public event Action<Vector2> MapPressed;

        /// <summary>Para os testes: o mapa está à vista.</summary>
        public bool MapShown => _map != null && !_map.ClassListContains(Hidden);

        /// <summary>Para os testes: a seta está à vista.</summary>
        public bool ArrowShown => _arrow != null && !_arrow.ClassListContains(Hidden);

        /// <summary>Para os testes: o último desenho do mapa.</summary>
        public MinimapPicture Picture => _picture;

        /// <summary>Para os testes: o mapa na tela lógica (x, y, largura, altura).</summary>
        public Rect MapRect => new Rect(18, 864, 140, 90);

        private void OnEnable()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _root = _document.rootVisualElement?.Q("mapa-root");
            if (_root == null) return;
            _stage = _root.Q("mapa-stage");
            _arrow = _root.Q("mapa-seta");
            _map = _root.Q("mapa");
            _arrow.generateVisualContent += DrawArrow;
            _map.generateVisualContent += DrawMap;
            _map.RegisterCallback<PointerDownEvent>(OnDown);
            _map.RegisterCallback<PointerMoveEvent>(OnMove);
            _map.RegisterCallback<PointerUpEvent>(OnUp);
            _map.RegisterCallback<PointerCancelEvent>(_ => _dragging = false);
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
        }

        /// <inheritdoc />
        public void ShowArrow(EdgeArrow arrow)
        {
            if (_root == null) OnEnable();
            if (_root == null) return;
            var on = arrow.Opacity > 0;
            _arrow.EnableInClassList(Hidden, !on);
            if (!on) return;
            _arrow.style.left = (float)arrow.Left;
            _arrow.style.top = (float)arrow.Top;
            _arrow.style.rotate = new Rotate(new Angle((float)arrow.Angle, AngleUnit.Radian));
            _arrow.style.opacity = (float)arrow.Opacity;
        }

        /// <inheritdoc />
        public void ShowMap(MinimapPicture picture)
        {
            if (_root == null) OnEnable();
            if (_root == null) return;
            _map.EnableInClassList(Hidden, picture == null);
            if (picture == null)
            {
                _dragging = false;
                return;
            }
            _picture = picture;
            _map.MarkDirtyRepaint();
        }

        private void OnDown(PointerDownEvent e)
        {
            _map.CapturePointer(e.pointerId);
            _dragging = true;
            Press(e.localPosition);
            e.StopPropagation();
        }

        private void OnMove(PointerMoveEvent e)
        {
            if (!_dragging) return;
            Press(e.localPosition);
            e.StopPropagation();
        }

        private void OnUp(PointerUpEvent e)
        {
            _dragging = false;
            if (_map.HasPointerCapture(e.pointerId)) _map.ReleasePointer(e.pointerId);
        }

        // HTML: ir2, o ponto do clique no canvas de 280 × 180.
        private void Press(Vector3 local)
        {
            var w = _map.layout.width > 0 ? _map.layout.width : 140;
            var h = _map.layout.height > 0 ? _map.layout.height : 90;
            MapPressed?.Invoke(new Vector2(local.x / w * (float)TableMinimap.Width, local.y / h * (float)TableMinimap.Height));
        }

        // HTML: o fundo arredondado, o tabuleiro, o âmbar, as peças de 3 px e o retângulo da tela com 3 px de traço.
        private void DrawMap(MeshGenerationContext ctx)
        {
            if (_picture == null) return;
            var p = ctx.painter2D;
            const float s = CanvasScale;
            p.fillColor = Background;
            p.BeginPath();
            RoundRect(p, 0, 0, 280 * s, 180 * s, 14 * s);
            p.Fill();
            Fill(p, ToElement(_picture.Board), BoardColor);
            if (_picture.Glow > 0)
            {
                var glow = GlowColor;
                glow.a = _picture.Glow;
                Fill(p, ToElement(_picture.Board), glow);
            }
            p.fillColor = PieceColor;
            foreach (var at in _picture.Pieces)
            {
                p.BeginPath();
                Box(p, new Rect((at.x - 1.5f) * s, (at.y - 1.5f) * s, 3 * s, 3 * s));
                p.Fill();
            }
            p.strokeColor = ViewColor;
            p.lineWidth = 3 * s;
            p.BeginPath();
            Box(p, ToElement(_picture.View));
            p.Stroke();
        }

        // HTML: o SVG da seta, M10 6 L30 20 L10 34 Z, contorno de 2,5 com junção redonda.
        private static void DrawArrow(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.fillColor = ArrowFill;
            p.strokeColor = ArrowStroke;
            p.lineWidth = 2.5f;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(10, 6));
            p.LineTo(new Vector2(30, 20));
            p.LineTo(new Vector2(10, 34));
            p.ClosePath();
            p.Fill();
            p.Stroke();
        }

        private static Rect ToElement(Rect r) =>
            new Rect(r.x * CanvasScale, r.y * CanvasScale, r.width * CanvasScale, r.height * CanvasScale);

        private static void Fill(Painter2D p, Rect r, Color c)
        {
            p.fillColor = c;
            p.BeginPath();
            Box(p, r);
            p.Fill();
        }

        private static void Box(Painter2D p, Rect r)
        {
            p.MoveTo(new Vector2(r.xMin, r.yMin));
            p.LineTo(new Vector2(r.xMax, r.yMin));
            p.LineTo(new Vector2(r.xMax, r.yMax));
            p.LineTo(new Vector2(r.xMin, r.yMax));
            p.ClosePath();
        }

        private static void RoundRect(Painter2D p, float x, float y, float w, float h, float r)
        {
            p.MoveTo(new Vector2(x + r, y));
            p.ArcTo(new Vector2(x + w, y), new Vector2(x + w, y + h), r);
            p.ArcTo(new Vector2(x + w, y + h), new Vector2(x, y + h), r);
            p.ArcTo(new Vector2(x, y + h), new Vector2(x, y), r);
            p.ArcTo(new Vector2(x, y), new Vector2(x + w, y), r);
            p.ClosePath();
        }

        // A tela de 1920 × 1080 no centro do painel, na maior escala que cabe (como a mesa).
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
