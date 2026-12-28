using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C12 · o desenho de uma casa-chave na planta de Merrowby (HTML: GWcasa, com translate(x, y) e scale(s)). Os
    /// caminhos SVG do HTML viram chamadas do Painter2D, transformadas à mão (o Painter2D não tem transformação).
    /// </summary>
    internal sealed class MapKeyHouseArt
    {
        private static readonly Color Ink = new Color32(0x3a, 0x2a, 0x1c, 0xff);
        private static readonly Color Cream = new Color32(0xf6, 0xef, 0xdc, 0xff);
        private static readonly Color Lamp = new Color32(0xf6, 0xe3, 0xa0, 0xff);
        private static readonly Color Red = new Color32(0xb3, 0x26, 0x1e, 0xff);
        private static readonly Color Blue = new Color32(0x2a, 0x55, 0xc9, 0xff);
        private static readonly Color Green = new Color32(0x2f, 0x8a, 0x4f, 0xff);
        private static readonly Color Amber = new Color32(0xf0, 0xa2, 0x1a, 0xff);
        private static readonly Color Door = new Color32(0x7a, 0x4a, 0x2a, 0xff);

        private readonly Painter2D _p;
        private readonly Vector2 _origin;
        private readonly float _scale;

        private MapKeyHouseArt(Painter2D p, Vector2 origin, float scale)
        {
            _p = p;
            _origin = origin;
            _scale = scale;
        }

        /// <summary>Desenha a casa <paramref name="kind"/> com a base em <paramref name="origin"/>.</summary>
        public static void Draw(Painter2D p, string kind, Vector2 origin, float scale)
        {
            var art = new MapKeyHouseArt(p, origin, scale);
            p.lineJoin = LineJoin.Round;
            art.Shadow();
            switch (kind)
            {
                case "ofi": art.Workshop(); break;
                case "glass": art.GlassCo(); break;
                case "pad": art.Bakery(); break;
                case "davy": art.Ellery(); break;
                case "cap": art.Chapel(); break;
                case "est": art.Station(); break;
            }
            p.lineJoin = LineJoin.Miter;
        }

        private Vector2 V(float x, float y) => _origin + new Vector2(x, y) * _scale;

        // HTML: ellipse(0, 2, 66, 9) rgba(60,40,20,.22).
        private void Shadow()
        {
            _p.BeginPath();
            for (var i = 0; i <= 32; i++)
            {
                var a = i / 32f * Mathf.PI * 2;
                var pt = V(Mathf.Cos(a) * 66, 2 + Mathf.Sin(a) * 9);
                if (i == 0) _p.MoveTo(pt);
                else _p.LineTo(pt);
            }
            _p.ClosePath();
            _p.fillColor = new Color(60 / 255f, 40 / 255f, 20 / 255f, 0.22f);
            _p.Fill();
        }

        // HTML: R(rx, ry, w, h, f), preenche e contorna.
        private void R(float x, float y, float w, float h, Color fill)
        {
            Poly(fill, Ink, 2.2f, (x, y), (x + w, y), (x + w, y + h), (x, y + h));
        }

        // Um polígono fechado (os caminhos "M…L…z" e "h/v/l" do HTML).
        private void Poly(Color fill, Color stroke, float width, params (float x, float y)[] pts)
        {
            _p.BeginPath();
            _p.MoveTo(V(pts[0].x, pts[0].y));
            for (var i = 1; i < pts.Length; i++) _p.LineTo(V(pts[i].x, pts[i].y));
            _p.ClosePath();
            if (fill.a > 0)
            {
                _p.fillColor = fill;
                _p.Fill();
            }
            if (width <= 0) return;
            _p.strokeColor = stroke;
            _p.lineWidth = width * _scale;
            _p.Stroke();
        }

        // Segmentos soltos (os "M… h/v/l" sem z, só contorno).
        private void Lines(Color stroke, float width, params (float x0, float y0, float x1, float y1)[] segments)
        {
            _p.strokeColor = stroke;
            _p.lineWidth = width * _scale;
            foreach (var s in segments)
            {
                _p.BeginPath();
                _p.MoveTo(V(s.x0, s.y0));
                _p.LineTo(V(s.x1, s.y1));
                _p.Stroke();
            }
        }

        // HTML: O(cx, cy, r, f).
        private void O(float cx, float cy, float r, Color fill)
        {
            _p.BeginPath();
            _p.Arc(V(cx, cy), r * _scale, 0, 360);
            _p.fillColor = fill;
            _p.Fill();
            _p.strokeColor = Ink;
            _p.lineWidth = 2.2f * _scale;
            _p.Stroke();
        }

        // Porta em arco: "M x0 y0 v-h a r r 0 0 1 2r 0 v h z" (sobe, meia-volta por cima, desce).
        private void ArchDoor(float left, float bottom, float height, float r, Color fill)
        {
            _p.BeginPath();
            _p.MoveTo(V(left, bottom));
            _p.LineTo(V(left, bottom - height));
            _p.Arc(V(left + r, bottom - height), r * _scale, 180, 360);
            _p.LineTo(V(left + 2 * r, bottom));
            _p.ClosePath();
            _p.fillColor = fill;
            _p.Fill();
            _p.strokeColor = Ink;
            _p.lineWidth = 2.2f * _scale;
            _p.Stroke();
        }

        private void Workshop()
        {
            R(-46, -52, 92, 52, new Color32(0xe9, 0xc9, 0x8f, 0xff));
            Poly(new Color32(0xa8, 0x54, 0x3a, 0xff), Ink, 2.2f, (-54, -52), (0, -96), (54, -52));
            R(22, -92, 12, 24, new Color32(0x8c, 0x5a, 0x3a, 0xff));
            R(-36, -34, 18, 34, new Color32(0x35, 0x50, 0x7c, 0xff));
            R(-6, -42, 42, 30, Lamp);
            Lines(Ink, 2.2f, (-6, -27, 36, -27), (8, -42, 8, -12), (22, -42, 22, -12));
            R(-6, -42, 14, 15, Red);
            R(22, -27, 14, 15, Blue);
            R(8, -27, 14, 15, Green);
            O(0, -68, 8, Amber);
        }

        private void GlassCo()
        {
            R(-66, -58, 132, 58, new Color32(0xd8, 0xc5, 0x9a, 0xff));
            Poly(new Color32(0x4c, 0x5b, 0x66, 0xff), Ink, 2.2f, (-72, -58), (72, -58), (60, -84), (-60, -84));
            R(-60, -80, 120, 16, new Color32(0x3f, 0x5a, 0x45, 0xff));
            // O letreiro "GLASS CO." é um Label do MapPaperView (HTML: T(…, 0, −68, 11, #F6EFDC)).
            Poly(Red, Ink, 2.2f, (-66, -44), (66, -44), (74, -32), (-74, -32));
            Lines(Cream, 6, (-44, -44, -48, -32), (-22, -44, -24, -32), (0, -44, 0, -32), (22, -44, 24, -32), (44, -44, 48, -32));
            R(-56, -28, 14, 24, Red);
            R(-40, -28, 14, 24, Amber);
            R(-24, -28, 14, 24, Green);
            R(2, -30, 20, 30, new Color32(0x6b, 0x45, 0x26, 0xff));
            R(30, -28, 14, 24, Blue);
            R(46, -28, 12, 24, new Color32(0xe4, 0xdd, 0xcb, 0xff));
        }

        private void Bakery()
        {
            R(-44, -50, 88, 50, new Color32(0xf1, 0xd9, 0xb0, 0xff));
            Poly(new Color32(0xc9, 0x78, 0x3c, 0xff), Ink, 2.2f, (-50, -50), (-30, -84), (30, -84), (50, -50));
            R(-28, -104, 12, 26, new Color32(0x8c, 0x5a, 0x3a, 0xff));
            // Fumaça: "M−22 −110 c−8−8 6−12 0−22".
            _p.BeginPath();
            _p.MoveTo(V(-22, -110));
            _p.BezierCurveTo(V(-30, -118), V(-16, -122), V(-22, -132));
            _p.strokeColor = new Color(150 / 255f, 140 / 255f, 120 / 255f, 0.8f);
            _p.lineWidth = 5 * _scale;
            _p.Stroke();
            Poly(Cream, Ink, 2.2f, (-44, -34), (44, -34), (50, -24), (-50, -24));
            Lines(new Color32(0xe7, 0x9a, 0x1c, 0xff), 6, (-30, -34, -33, -24), (-10, -34, -11, -24), (10, -34, 11, -24), (30, -34, 33, -24));
            R(-34, -20, 30, 16, Lamp);
            R(8, -22, 18, 22, Door);
            // O pão na vitrine: ellipse(−19, −12, 9, 4).
            _p.BeginPath();
            for (var i = 0; i <= 24; i++)
            {
                var a = i / 24f * Mathf.PI * 2;
                var pt = V(-19 + Mathf.Cos(a) * 9, -12 + Mathf.Sin(a) * 4);
                if (i == 0) _p.MoveTo(pt);
                else _p.LineTo(pt);
            }
            _p.ClosePath();
            _p.fillColor = new Color32(0xc9, 0x8a, 0x3c, 0xff);
            _p.Fill();
            _p.strokeColor = Ink;
            _p.lineWidth = 2.2f * _scale;
            _p.Stroke();
        }

        private void Ellery()
        {
            R(-34, -74, 68, 74, new Color32(0xcf, 0xd8, 0xc0, 0xff));
            Poly(new Color32(0x5d, 0x6b, 0x78, 0xff), Ink, 2.2f, (-40, -74), (0, -112), (40, -74));
            // A janela em arco com caixilho: "M−12 −30 v−22 a12 12 0 0 1 24 0 v22 z" e a cruz.
            ArchDoor(-12, -30, 22, 12, Lamp);
            Lines(Ink, 2.2f, (0, -64, 0, -30), (-12, -46, 12, -46));
            R(-26, -22, 14, 22, Door);
            R(14, -22, 12, 12, Lamp);
            O(-52, -18, 16, new Color32(0x6f, 0x9a, 0x5a, 0xff));
        }

        private void Station()
        {
            var wall = (Color)new Color32(0xd9, 0xb4, 0x8a, 0xff);
            R(-52, -40, 104, 40, wall);
            Poly(new Color32(0x7a, 0x4a, 0x3a, 0xff), Ink, 2.2f, (-62, -40), (62, -40), (48, -60), (-48, -60));
            R(-10, -78, 20, 26, wall);
            O(0, -66, 7, Cream);
            Lines(Ink, 2.2f, (0, -66, 0, -70), (0, -66, 3, -66));
            R(-40, -26, 14, 26, Lamp);
            R(-12, -26, 24, 18, Lamp);
            R(26, -26, 14, 26, Lamp);
        }

        private void Chapel()
        {
            var roof = (Color)new Color32(0x6a, 0x5a, 0x52, 0xff);
            R(-38, -48, 76, 48, new Color32(0xd6, 0xd0, 0xc0, 0xff));
            Poly(roof, Ink, 2.2f, (-44, -48), (0, -78), (44, -48));
            R(-12, -108, 24, 62, new Color32(0xcf, 0xc8, 0xb6, 0xff));
            Poly(roof, Ink, 2.2f, (-16, -108), (0, -140), (16, -108));
            Lines(Ink, 2.2f, (0, -140, 0, -154), (-5, -148, 5, -148));
            ArchDoor(-6, -96, 12, 6, Ink);
            ArchDoor(-9, 0, 20, 9, Door);
            var glass = (Color)new Color32(0x4a, 0x6f, 0xc0, 0xff);
            R(-32, -36, 10, 18, glass);
            R(22, -36, 10, 18, glass);
        }
    }
}
