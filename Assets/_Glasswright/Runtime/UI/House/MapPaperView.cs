using System.Collections.Generic;
using Glasswright.Core.House;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C12 · a planta de Merrowby desenhada numa textura na folha do mapa (HTML: ft(1500, 920, cw) na mesa do mapa):
    /// papel com manchas e hachura, canal com ondas, píer, casas de fundo, árvores, ruas, praça com chafariz, rosa dos
    /// ventos, escala e moldura. Os sorteios vêm do <see cref="TownMapPlan"/>; os textos são Labels localizados.
    /// </summary>
    public sealed class MapPaperView : MonoBehaviour
    {
        private const int CanvasWidth = (int)TownMapPlan.CanvasWidth;
        private const int CanvasHeight = (int)TownMapPlan.CanvasHeight;

        // HTML: Ps (tinta) e as cores do cw.
        private static readonly Color Ink = new Color32(0x4a, 0x44, 0x3a, 0xff);
        private static readonly Color Water = new Color32(0xbc, 0xd0, 0xc8, 0xff);
        private static readonly Color Wave = new Color32(0x8f, 0xb0, 0xaa, 0xff);
        private static readonly Color StreetEdge = new Color32(0xb9, 0xa2, 0x74, 0xff);
        private static readonly Color StreetFill = new Color32(0xf8, 0xee, 0xd6, 0xff);
        private static readonly Color[] Roofs = { new Color32(0xc0, 0x8a, 0x66, 0xff), new Color32(0xb5, 0x7a, 0x5a, 0xff), new Color32(0x9a, 0x7a, 0x62, 0xff) };

        [SerializeField] private UIDocument _document;

        [Tooltip("A folha do mapa que recebe a textura.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("Pixels da textura por pixel do canvas.")]
        [SerializeField] private float _pixelRatio = 1f;

        [Tooltip("Os textos da planta (nomes de rua, título, escala…).")]
        [SerializeField] private MapLabelText[] _labels = new MapLabelText[0];

        private PaperTexture _paperTexture;
        private readonly List<MapMark> _specks = new List<MapMark>();
        private readonly List<MapMark> _houses = new List<MapMark>();
        private readonly List<MapMark> _trees = new List<MapMark>();
        private VisualElement _root;

        public RenderTexture Texture => _paperTexture?.Texture;

        /// <summary>O texto de um rótulo da planta (testes).</summary>
        public string LabelText(string name) => _root?.Q<Label>(name)?.text ?? "";

        private void Awake()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            TownMapPlan.Paper(_specks, _houses);
            TownMapPlan.Trees(_trees);
            if (_document.panelSettings == null) return;
            _paperTexture = new PaperTexture(_document, _sheet, CanvasWidth, CanvasHeight, _pixelRatio, "MapPaper");
        }

        private void OnEnable()
        {
            _root = _document.rootVisualElement;
            var drawing = _root.Q("mapa-desenho");
            if (drawing != null) drawing.generateVisualContent += Draw;
            var frame = _root.Q("mapa-moldura");
            if (frame != null) frame.generateVisualContent += DrawFrame;
            foreach (var l in _labels)
            {
                var label = _root.Q<Label>(l.Label);
                if (label != null && l.Text != null && !l.Text.IsEmpty) label.text = l.Text.GetLocalizedString();
            }
        }

        private void OnDestroy() => _paperTexture?.Release();

        private static float X(double u) => (float)TownMapPlan.X(u);
        private static float Y(double u) => (float)TownMapPlan.Y(u);

        private void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            const float e = CanvasWidth, t = CanvasHeight;
            // Manchas do papel: rgba(90,75,50, a·0,05).
            foreach (var m in _specks) FillRect(p, m.X, m.Y, m.Width, m.Height, new Color(90 / 255f, 75 / 255f, 50 / 255f, (float)m.Value));
            // Quarteirões hachurados.
            p.strokeColor = new Color(168 / 255f, 140 / 255f, 92 / 255f, 0.3f);
            p.lineWidth = 1.4f;
            for (var u = -t; u < e; u += 9)
            {
                p.BeginPath();
                p.MoveTo(new Vector2(u, t));
                p.LineTo(new Vector2(u + t, 0));
                p.Stroke();
            }
            // O canal: água, 5 ondas e a margem a tinta.
            CanalPath(p, 0);
            p.LineTo(new Vector2(e, t));
            p.LineTo(new Vector2(0, t));
            p.ClosePath();
            p.fillColor = Water;
            p.Fill();
            p.lineWidth = 2;
            for (var u = 1; u < 6; u++)
            {
                CanalPath(p, u * 15);
                p.strokeColor = new Color(Wave.r, Wave.g, Wave.b, 0.55f - u * 0.07f);
                p.Stroke();
            }
            CanalPath(p, 0);
            p.lineWidth = 4;
            p.strokeColor = Ink;
            p.Stroke();
            // Píer de madeira.
            FillRect(p, X(0.2), Y(0.29), 10, Y(0.44) - Y(0.29), Ink);
            for (var u = 0; u < 6; u++) FillRect(p, X(0.2) - 6, Y(0.3) + u * 22, 22, 3, Ink);
            // Casas de fundo, a 60%.
            foreach (var h in _houses)
            {
                var x0 = (float)h.X;
                var y0 = (float)h.Y;
                var ww = (float)h.Width;
                var hh = (float)h.Height;
                var line = new Color(0x8c / 255f, 0x73 / 255f, 0x50 / 255f, 0.6f);
                FillRect(p, x0, y0, ww, hh, new Color(0xdc / 255f, 0xc7 / 255f, 0x9c / 255f, 0.6f));
                StrokeRect(p, x0, y0, ww, hh, line, 1.2f);
                var roof = Roofs[(int)h.Value];
                p.BeginPath();
                p.MoveTo(new Vector2(x0 - 3, y0));
                p.LineTo(new Vector2(x0 + ww / 2, y0 - hh * 0.55f));
                p.LineTo(new Vector2(x0 + ww + 3, y0));
                p.ClosePath();
                p.fillColor = new Color(roof.r, roof.g, roof.b, 0.6f);
                p.Fill();
                p.strokeColor = line;
                p.lineWidth = 1.2f;
                p.Stroke();
            }
            // Árvores na margem.
            foreach (var tr in _trees)
            {
                var c = new Vector2((float)tr.X, (float)tr.Y);
                p.BeginPath();
                p.Arc(c, 11, 0, 360);
                p.fillColor = new Color32(0x8f, 0xae, 0x78, 0xff);
                p.Fill();
                p.strokeColor = new Color32(0x5a, 0x6b, 0x48, 0xff);
                p.lineWidth = 1.5f;
                p.Stroke();
                p.BeginPath();
                p.MoveTo(c + new Vector2(0, 11));
                p.LineTo(c + new Vector2(0, 18));
                p.strokeColor = Ink;
                p.lineWidth = 2;
                p.Stroke();
            }
            // Ruas: contorno largo e miolo creme.
            var streets = TownMapPlan.Streets;
            for (var d = 0; d < streets.Length; d++) Street(p, streets[d], (d < 3 ? 19 : 15) + 5, StreetEdge);
            for (var d = 0; d < streets.Length; d++) Street(p, streets[d], d < 3 ? 19 : 15, StreetFill);
            // Praça do mercado com chafariz.
            var sq = new Vector2(X(0.2), Y(-0.1));
            Circle(p, sq, 36, StreetFill, StreetEdge, 3);
            Circle(p, sq, 14, Water, Ink, 2);
            Circle(p, sq, 4, Ink, Color.clear, 0);
            // Casas-chave (HTML: GWcasa ao lado de cada alfinete).
            foreach (var k in TownMapPlan.KeyHouseSites)
                MapKeyHouseArt.Draw(p, k.Kind, new Vector2((float)k.X, (float)k.Y), (float)TownMapPlan.KeyHouseScale);
            // Rosa dos ventos e escala.
            var rose = new Vector2(e - 110, 104);
            p.BeginPath();
            p.Arc(rose, 52, 0, 360);
            p.strokeColor = Ink;
            p.lineWidth = 2;
            p.Stroke();
            for (var u = 0; u < 8; u++)
            {
                var a = u / 8f * 6.283f;
                var len = u % 2 == 1 ? 30 : 62;
                p.BeginPath();
                p.MoveTo(rose);
                p.LineTo(rose + new Vector2(Mathf.Sin(a) * len, -Mathf.Cos(a) * len));
                p.Stroke();
            }
            FillRect(p, 46, t - 54, 200, 3, Ink);
            for (var u = 0; u <= 4; u++) FillRect(p, 46 + u * 50, t - 62, 2, 12, Ink);
        }

        // A moldura dupla vai por cima dos textos (HTML: strokeRect no fim do cw).
        private static void DrawFrame(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            StrokeRect(p, 14, 14, CanvasWidth - 28, CanvasHeight - 28, Ink, 6);
            StrokeRect(p, 24, 24, CanvasWidth - 48, CanvasHeight - 48, Ink, 1.5f);
        }

        // HTML: o(u), a margem do canal deslocada u px para baixo.
        private static void CanalPath(Painter2D p, float u)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(0, Y(0.3) + u));
            p.BezierCurveTo(new Vector2(X(-0.4), Y(0.22) + u), new Vector2(X(-0.2), Y(0.36) + u), new Vector2(X(0.05), Y(0.3) + u));
            p.BezierCurveTo(new Vector2(X(0.3), Y(0.25) + u), new Vector2(X(0.5), Y(0.36) + u), new Vector2(CanvasWidth, Y(0.3) + u));
        }

        private static void Street(Painter2D p, Unity.Mathematics.double2[] points, float width, Color color)
        {
            p.BeginPath();
            for (var v = 0; v < points.Length; v++)
            {
                var pt = new Vector2(X(points[v].x), Y(points[v].y));
                if (v == 0) p.MoveTo(pt);
                else p.LineTo(pt);
            }
            p.strokeColor = color;
            p.lineWidth = width;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            p.Stroke();
            p.lineJoin = LineJoin.Miter;
            p.lineCap = LineCap.Butt;
        }

        private static void Circle(Painter2D p, Vector2 c, float r, Color fill, Color stroke, float width)
        {
            p.BeginPath();
            p.Arc(c, r, 0, 360);
            p.fillColor = fill;
            p.Fill();
            if (width <= 0) return;
            p.strokeColor = stroke;
            p.lineWidth = width;
            p.Stroke();
        }

        private static void FillRect(Painter2D p, double x, double y, double w, double h, Color color)
        {
            p.BeginPath();
            p.MoveTo(new Vector2((float)x, (float)y));
            p.LineTo(new Vector2((float)(x + w), (float)y));
            p.LineTo(new Vector2((float)(x + w), (float)(y + h)));
            p.LineTo(new Vector2((float)x, (float)(y + h)));
            p.ClosePath();
            p.fillColor = color;
            p.Fill();
        }

        private static void StrokeRect(Painter2D p, float x, float y, float w, float h, Color color, float width)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(x, y));
            p.LineTo(new Vector2(x + w, y));
            p.LineTo(new Vector2(x + w, y + h));
            p.LineTo(new Vector2(x, y + h));
            p.ClosePath();
            p.strokeColor = color;
            p.lineWidth = width;
            p.Stroke();
        }
    }
}
