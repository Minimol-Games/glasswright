using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E05, E08, C12 · o pincel dos desenhos em movimento: o Painter2D com o que eles usam do canvas do HTML e ele não tem
    /// (translate, rotate, scale, globalAlpha, sombra borrada, gradiente radial e muitos pontos de uma vez). Uma forma que
    /// termina em curva não leva Close: ele risca uma linha até o canto do desenho.
    /// </summary>
    internal sealed class CanvasBrush
    {
        private const int DotSides = 8, GlowSides = 48;

        // A sombra do canvas é uma gaussiana de desvio blur / 2: três traços cada vez mais finos e o miolo.
        private static readonly Vector2[] ShadowRings = { new Vector2(.9f, .08f), new Vector2(.55f, .15f), new Vector2(.25f, .23f) };

        private readonly MeshGenerationContext _context;
        private readonly Painter2D _p;

        private Vector2 _origin;
        private float _cos = 1, _sin, _scale = 1;

        public CanvasBrush(MeshGenerationContext context)
        {
            _context = context;
            _p = context.painter2D;
        }

        /// <summary>HTML: globalAlpha.</summary>
        public float Alpha { get; set; } = 1;

        /// <summary>HTML: save, translate, rotate e scale; o que volta desfaz com <see cref="Pop"/>.</summary>
        public (Vector2, float, float, float) Push(float x, float y, float rotation = 0, float scale = 1)
        {
            var saved = (_origin, _cos, _sin, _scale);
            _origin = At(x, y);
            float c = Mathf.Cos(rotation), s = Mathf.Sin(rotation);
            (_cos, _sin) = (_cos * c - _sin * s, _sin * c + _cos * s);
            _scale *= scale;
            return saved;
        }

        public void Pop((Vector2, float, float, float) saved) => (_origin, _cos, _sin, _scale) = saved;

        public void Begin() => _p.BeginPath();

        public void Move(float x, float y) => _p.MoveTo(At(x, y));

        public void Line(float x, float y) => _p.LineTo(At(x, y));

        public void Curve(float cx, float cy, float x, float y) => _p.QuadraticCurveTo(At(cx, cy), At(x, y));

        public void Cubic(float ax, float ay, float bx, float by, float x, float y) => _p.BezierCurveTo(At(ax, ay), At(bx, by), At(x, y));

        /// <summary>
        /// Uma curva cúbica tracejada, somada ao caminho aberto (HTML: setLineDash e lineDashOffset, que o Painter2D não
        /// tem). <paramref name="walked"/> é onde o tracejado começa; devolve onde parou.
        /// </summary>
        public float Dashes(Vector2 a, Vector2 c1, Vector2 c2, Vector2 z, float on, float off, float walked = 0, int steps = 160)
        {
            var last = a;
            var drawing = false;
            for (var i = 1; i <= steps; i++)
            {
                float u = i / (float)steps, v = 1 - u;
                var next = v * v * v * a + 3 * v * v * u * c1 + 3 * v * u * u * c2 + u * u * u * z;
                walked += Vector2.Distance(last, next);
                var dash = Mathf.Repeat(walked, on + off) < on;
                if (dash && !drawing) Move(last.x, last.y);
                if (dash) Line(next.x, next.y);
                drawing = dash;
                last = next;
            }
            return walked;
        }

        public void Close() => _p.ClosePath();

        public void Circle(float x, float y, float radius) => Arc(x, y, radius, 0, Mathf.PI * 2);

        public void Arc(float x, float y, float radius, float from, float to)
        {
            _p.BeginPath();
            _p.Arc(At(x, y), radius * _scale, from * Mathf.Rad2Deg, to * Mathf.Rad2Deg);
        }

        public void Ellipse(float x, float y, float rx, float ry)
        {
            const int sides = 32;
            _p.BeginPath();
            for (var i = 0; i < sides; i++)
            {
                var side = Side(i, sides);
                if (i == 0) Move(x + side.x * rx, y + side.y * ry);
                else Line(x + side.x * rx, y + side.y * ry);
            }
            _p.ClosePath();
        }

        public void Polygon(params Vector2[] points)
        {
            _p.BeginPath();
            for (var i = 0; i < points.Length; i++)
                if (i == 0) Move(points[i].x, points[i].y);
                else Line(points[i].x, points[i].y);
            _p.ClosePath();
        }

        public void Rect(float x, float y, float w, float h, float radius = 0)
        {
            _p.BeginPath();
            if (radius <= 0)
            {
                Move(x, y);
                Line(x + w, y);
                Line(x + w, y + h);
                Line(x, y + h);
            }
            else
            {
                Move(x + radius, y);
                Corner(x + w, y, x + w, y + h, radius);
                Corner(x + w, y + h, x, y + h, radius);
                Corner(x, y + h, x, y, radius);
                Corner(x, y, x + w, y, radius);
            }
            _p.ClosePath();
        }

        private void Corner(float x1, float y1, float x2, float y2, float radius) =>
            _p.ArcTo(At(x1, y1), At(x2, y2), radius * _scale);

        public void Fill(Color color)
        {
            _p.fillColor = Faded(color);
            _p.Fill();
        }

        public void Stroke(Color color, float width, bool round = false)
        {
            _p.strokeColor = Faded(color);
            _p.lineWidth = width * _scale;
            _p.lineCap = round ? LineCap.Round : LineCap.Butt;
            _p.lineJoin = round ? LineJoin.Round : LineJoin.Miter;
            _p.Stroke();
        }

        /// <summary>
        /// A sombra do contorno: <paramref name="blur"/> e <paramref name="drop"/> em px da tela, que o canvas não escala nem
        /// gira (HTML: shadowBlur e shadowOffsetY).
        /// </summary>
        public void Shadow(Vector2[] points, Color color, float blur, float drop)
        {
            var origin = _origin;
            _origin += new Vector2(0, drop);
            Polygon(points);
            foreach (var ring in ShadowRings)
                Stroke(new Color(color.r, color.g, color.b, color.a * ring.y), 2 * blur * ring.x / _scale, true);
            Fill(new Color(color.r, color.g, color.b, color.a * .5f));
            _origin = origin;
        }

        /// <summary>A luz redonda que some na beira (HTML: createRadialGradient de duas paradas).</summary>
        public void Glow(float x, float y, float radius, Color middle)
        {
            var mesh = _context.Allocate(GlowSides + 1, GlowSides * 3);
            var edge = middle;
            edge.a = 0;
            var center = At(x, y);
            mesh.SetNextVertex(Point(center, Faded(middle)));
            for (var i = 0; i < GlowSides; i++) mesh.SetNextVertex(Point(center + Side(i, GlowSides) * radius * _scale, edge));
            Fan(mesh, 0, GlowSides);
        }

        /// <summary>Muitos pontos redondos numa malha só: x, y e o raio em xyz, a opacidade em w.</summary>
        public void Dots(System.Collections.Generic.List<Vector4> dots, Color color)
        {
            if (dots.Count == 0) return;
            var mesh = _context.Allocate(dots.Count * (DotSides + 1), dots.Count * DotSides * 3);
            foreach (var d in dots)
            {
                var tint = Faded(new Color(color.r, color.g, color.b, d.w));
                var center = At(d.x, d.y);
                mesh.SetNextVertex(Point(center, tint));
                for (var i = 0; i < DotSides; i++) mesh.SetNextVertex(Point(center + Side(i, DotSides) * d.z * _scale, tint));
            }
            for (var n = 0; n < dots.Count; n++) Fan(mesh, n * (DotSides + 1), DotSides);
        }

        private static Vector2 Side(int i, int sides)
        {
            var a = Mathf.PI * 2 * i / sides;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        private static Vertex Point(Vector2 at, Color tint) =>
            new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = tint };

        private static void Fan(MeshWriteData mesh, int first, int sides)
        {
            for (var i = 0; i < sides; i++)
            {
                mesh.SetNextIndex((ushort)first);
                mesh.SetNextIndex((ushort)(first + 1 + i));
                mesh.SetNextIndex((ushort)(first + 1 + (i + 1) % sides));
            }
        }

        private Vector2 At(float x, float y) =>
            _origin + new Vector2(x * _cos - y * _sin, x * _sin + y * _cos) * _scale;

        private Color Faded(Color color)
        {
            color.a *= Alpha;
            return color;
        }
    }
}
