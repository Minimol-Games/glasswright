using System.Globalization;
using Glasswright.Core.House;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C11 · a planta azul que vem junto da carta das encomendas por correio: um painel de UI Toolkit de 1200 × 800 (o
    /// canvas PC do HTML) desenhado numa textura, com a parede hachurada, a janela, as cotas, o detalhe do caixilho, as
    /// notas e o carimbo. HTML: gwPlantaSVG, com o estilo da mesa do correio.
    /// </summary>
    public sealed class PlanPaperView : MonoBehaviour
    {
        internal const int CanvasWidth = 1200;
        internal const int CanvasHeight = 800;

        // HTML: B = #E9F0FF, Bf = rgba(233,240,255,.38), Bff = rgba(233,240,255,.14).
        private static readonly Color Ink = new Color(233 / 255f, 240 / 255f, 1f);
        private static readonly Color Faint = new Color(233 / 255f, 240 / 255f, 1f, 0.38f);
        private static readonly Color Fainter = new Color(233 / 255f, 240 / 255f, 1f, 0.14f);
        private static readonly Color WindowFill = new Color(233 / 255f, 240 / 255f, 1f, 0.06f);
        private static readonly Color LeadFill = new Color(233 / 255f, 240 / 255f, 1f, 0.18f);

        // Da linha de base ao topo da caixa do Label (0,8 × o corpo) e meia largura da caixa das cotas.
        private const float Ascent = 0.8f;
        private const float DimensionHalfWidth = 150;

        [SerializeField] private UIDocument _document;

        [Tooltip("A face de cima da planta, que recebe a textura.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("Pixels da textura por pixel do canvas do HTML.")]
        [SerializeField, Range(1f, 3f)] private float _pixelRatio = 1.5f;

        private PaperTexture _paperTexture;
        private VisualElement _root;
        private PlanSheet _plan;
        private double4[] _hatch = new double4[0];
        private PlanPaperTexts _texts = new PlanPaperTexts();

        /// <summary>A planta mostrada; nula antes do primeiro Show.</summary>
        public PlanSheet Plan => _plan;

        /// <summary>A textura com a planta desenhada.</summary>
        public RenderTexture Texture => _paperTexture?.Texture;

        /// <summary>Os textos na tela, para os testes: cabeçalho, obra, cotas, notas e o carimbo, separados por "|".</summary>
        public string Text => _root == null ? "" : string.Join("|",
            Q("planta-cab").text, Q("planta-obra-titulo").text, Q("planta-largura").text, Q("planta-altura").text,
            Q("planta-nota-1").text, Q("planta-nota-2").text, Q("planta-val-obra").text, Q("planta-val-local").text,
            Q("planta-val-des").text, Q("planta-val-data").text);

        private Label Q(string name) => _root.Q<Label>(name);

        private void Awake()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            if (_document.panelSettings == null) return;
            _paperTexture = new PaperTexture(_document, _sheet, CanvasWidth, CanvasHeight, _pixelRatio, "PlanPaper");
        }

        private void OnEnable()
        {
            _root = _document.rootVisualElement.Q("planta");
            _root.generateVisualContent += Draw;
            Fill();
        }

        private void OnDisable()
        {
            if (_root != null) _root.generateVisualContent -= Draw;
        }

        private void OnDestroy() => _paperTexture?.Release();

        /// <summary>Desenha a planta da janela com os textos da encomenda.</summary>
        public void Show(PlanSheet plan, PlanPaperTexts texts)
        {
            _plan = plan;
            _hatch = plan?.Hatch() ?? new double4[0];
            _texts = texts ?? new PlanPaperTexts();
            if (_root != null) Fill();
        }

        private void Fill()
        {
            var t = _texts;
            var culture = CultureInfo.CurrentCulture;
            Q("planta-cab").text = t.Header.ToUpper(culture);
            Q("planta-obra-titulo").text = t.Work.ToUpper(culture);
            Q("planta-vao").text = t.Opening.ToUpper(culture);
            Q("planta-caixilho").text = t.FrameDetail.ToUpper(culture);
            Q("planta-chumbo").text = t.Lead;
            Q("planta-vidro").text = t.Glass;
            Q("planta-moldura").text = t.Frame + " · " + t.Putty;
            Q("planta-nota-1").text = t.Notes.Length > 0 ? t.Notes[0] : "";
            Q("planta-nota-2").text = t.Notes.Length > 1 ? t.Notes[1] : "";
            Q("planta-rot-obra").text = t.WorkLabel.ToUpper(culture);
            Q("planta-rot-local").text = t.PlaceLabel.ToUpper(culture);
            Q("planta-rot-des").text = t.DrawerLabel.ToUpper(culture);
            Q("planta-rot-data").text = t.DateLabel.ToUpper(culture);
            Q("planta-val-obra").text = t.Work;
            Q("planta-val-local").text = t.Place + " · " + t.ScaleLabel;
            Q("planta-val-des").text = t.Drawer;
            Q("planta-val-data").text = t.Date;
            var width = Q("planta-largura");
            var height = Q("planta-altura");
            var opening = Q("planta-vao");
            if (_plan == null)
            {
                width.text = height.text = "";
                _root.MarkDirtyRepaint();
                return;
            }
            var r = _plan.Window;
            // HTML: o vão em (ox + w/2 + 10, oy + h/2 − 12), a cota de largura centrada em (ox + w/2, dimY − 12).
            opening.style.left = (float)(r.x + r.z / 2 + 10);
            opening.style.top = (float)(r.y + r.w / 2 - 12) - Ascent * 24;
            width.text = (_plan.Round ? "Ø " : "") + _plan.WidthCm + " cm";
            width.style.left = (float)(r.x + r.z / 2) - DimensionHalfWidth;
            width.style.top = (float)(_plan.WidthDimensionY - 12) - Ascent * 32;
            // HTML: a cota de altura girada −90° em (dimX − 14, oy + h/2); nada no óculo e na rosácea.
            height.text = _plan.Round ? "" : _plan.HeightCm + " cm";
            var hx = (float)(_plan.HeightDimensionX - 14);
            var hy = (float)(r.y + r.w / 2);
            height.style.left = hx - DimensionHalfWidth;
            height.style.top = hy - Ascent * 32;
            height.style.transformOrigin = new TransformOrigin(DimensionHalfWidth, Ascent * 32);
            height.style.rotate = new Rotate(Angle.Degrees(-90));
            _root.MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.lineJoin = LineJoin.Miter;
            // HTML: a grade de 24 px (pattern gwd-grade) e as duas molduras.
            p.strokeColor = Fainter;
            p.lineWidth = 1;
            p.BeginPath();
            for (var x = 0; x <= CanvasWidth; x += 24) Line(p, x, 0, x, CanvasHeight);
            for (var y = 0; y <= CanvasHeight; y += 24) Line(p, 0, y, CanvasWidth, y);
            p.Stroke();
            StrokeRect(p, 22, 22, 1156, 756, Ink, 2.4f);
            StrokeRect(p, 32, 32, 1136, 736, Faint, 1);
            DrawCaseDetail(p);
            DrawTitleBlock(p);
            if (_plan == null) return;
            var r = _plan.Window;
            float ox = (float)r.x, oy = (float)r.y, w = (float)r.z, h = (float)r.w;
            // A parede hachurada fora da janela e o contorno dela.
            p.strokeColor = Faint;
            p.lineWidth = 1.2f;
            p.BeginPath();
            foreach (var s in _hatch) Line(p, (float)s.x, (float)s.y, (float)s.z, (float)s.w);
            p.Stroke();
            var wall = _plan.Wall;
            StrokeRect(p, (float)wall.x, (float)wall.y, (float)wall.z, (float)wall.w, Ink, 2);
            // A janela.
            var outline = _plan.Outline;
            if (outline.Length > 2)
            {
                p.BeginPath();
                p.MoveTo(new Vector2((float)outline[0].x, (float)outline[0].y));
                for (var i = 1; i < outline.Length; i++) p.LineTo(new Vector2((float)outline[i].x, (float)outline[i].y));
                p.ClosePath();
                p.fillColor = WindowFill;
                p.Fill();
                p.strokeColor = Ink;
                p.lineWidth = 3.2f;
                p.lineJoin = LineJoin.Round;
                p.Stroke();
                p.lineJoin = LineJoin.Miter;
            }
            // Os eixos tracejados (stroke-dasharray 14 6 3 6).
            p.strokeColor = Faint;
            p.lineWidth = 1.2f;
            p.BeginPath();
            DashDot(p, new Vector2(ox + w / 2, oy - 30), new Vector2(ox + w / 2, oy + h + 30));
            DashDot(p, new Vector2(ox - 30, oy + h / 2), new Vector2(ox + w + 30, oy + h / 2));
            p.Stroke();
            // O peitoril, nas janelas que não são redondas.
            if (!_plan.Round) StrokeRect(p, ox - 26, oy + h, w + 52, 14, Ink, 1.8f);
            // A cota de largura e as linhas de chamada.
            var dimY = (float)_plan.WidthDimensionY;
            var dimX = (float)_plan.HeightDimensionX;
            p.strokeColor = Faint;
            p.lineWidth = 1;
            p.BeginPath();
            Line(p, ox, oy + h + 22, ox, dimY + 12);
            Line(p, ox + w, oy + h + 22, ox + w, dimY + 12);
            if (!_plan.Round)
            {
                Line(p, ox - 20, oy, dimX - 12, oy);
                Line(p, ox - 20, oy + h, dimX - 12, oy + h);
            }
            p.Stroke();
            Arrow(p, ox, dimY, ox + w, dimY);
            if (!_plan.Round) Arrow(p, dimX, oy, dimX, oy + h);
        }

        // HTML: o detalhe do caixilho em translate(770 190).
        private static void DrawCaseDetail(Painter2D p)
        {
            const float x = 770, y = 190;
            StrokeRect(p, x, y, 60, 170, Ink, 2);
            p.strokeColor = Faint;
            p.lineWidth = 1;
            p.BeginPath();
            Line(p, x, y, x + 60, y + 170);
            Line(p, x + 60, y, x, y + 170);
            Line(p, x + 136, y + 52, x + 176, y + 30);
            Line(p, x + 170, y + 64, x + 188, y + 64);
            p.Stroke();
            foreach (var ry in new[] { 58f, 102f })
            {
                p.BeginPath();
                Rect(p, x + 60, y + ry, 110, 10);
                p.fillColor = LeadFill;
                p.Fill();
                p.strokeColor = Ink;
                p.lineWidth = 2;
                p.Stroke();
            }
            p.strokeColor = Ink;
            p.lineWidth = 2.4f;
            p.BeginPath();
            Line(p, x + 120, y + 48, x + 120, y + 122);
            Line(p, x + 110, y + 48, x + 130, y + 48);
            Line(p, x + 110, y + 122, x + 130, y + 122);
            Line(p, x + 116, y + 68, x + 116, y + 102);
            Line(p, x + 124, y + 68, x + 124, y + 102);
            p.Stroke();
            p.lineWidth = 1.4f;
            p.BeginPath();
            foreach (var cy in new[] { 52f, 96f })
            {
                p.MoveTo(new Vector2(x + 60, y + cy));
                p.BezierCurveTo(new Vector2(x + 68, y + cy + 6), new Vector2(x + 68, y + cy + 16), new Vector2(x + 60, y + cy + 22));
            }
            p.Stroke();
        }

        // HTML: o carimbo em translate(760 560): 390 × 180, linhas a cada 45 e a divisória em x = 110.
        private static void DrawTitleBlock(Painter2D p)
        {
            const float x = 760, y = 560;
            StrokeRect(p, x, y, 390, 180, Ink, 2);
            p.strokeColor = Ink;
            p.lineWidth = 1.2f;
            p.BeginPath();
            for (var k = 1; k <= 3; k++) Line(p, x, y + 45 * k, x + 390, y + 45 * k);
            Line(p, x + 110, y, x + 110, y + 180);
            p.Stroke();
        }

        // HTML: seta = linha de 1,6 px com um ponto de raio 3,2 em cada ponta.
        private static void Arrow(Painter2D p, float x1, float y1, float x2, float y2)
        {
            p.strokeColor = Ink;
            p.lineWidth = 1.6f;
            p.BeginPath();
            Line(p, x1, y1, x2, y2);
            p.Stroke();
            p.fillColor = Ink;
            foreach (var c in new[] { new Vector2(x1, y1), new Vector2(x2, y2) })
            {
                p.BeginPath();
                p.Arc(c, 3.2f, Angle.Degrees(0), Angle.Degrees(360));
                p.Fill();
            }
        }

        private static void DashDot(Painter2D p, Vector2 a, Vector2 b)
        {
            var len = Vector2.Distance(a, b);
            var dir = (b - a) / len;
            float[] pattern = { 14, 6, 3, 6 };
            var t = 0f;
            for (var i = 0; t < len; i++)
            {
                var d = pattern[i % 4];
                if (i % 2 == 0) Line(p, a + dir * t, a + dir * Mathf.Min(t + d, len));
                t += d;
            }
        }

        private static void StrokeRect(Painter2D p, float x, float y, float w, float h, Color c, float width)
        {
            p.strokeColor = c;
            p.lineWidth = width;
            p.BeginPath();
            Rect(p, x, y, w, h);
            p.Stroke();
        }

        private static void Rect(Painter2D p, float x, float y, float w, float h)
        {
            p.MoveTo(new Vector2(x, y));
            p.LineTo(new Vector2(x + w, y));
            p.LineTo(new Vector2(x + w, y + h));
            p.LineTo(new Vector2(x, y + h));
            p.ClosePath();
        }

        private static void Line(Painter2D p, float x1, float y1, float x2, float y2) =>
            Line(p, new Vector2(x1, y1), new Vector2(x2, y2));

        private static void Line(Painter2D p, Vector2 a, Vector2 b)
        {
            p.MoveTo(a);
            p.LineTo(b);
        }
    }
}
