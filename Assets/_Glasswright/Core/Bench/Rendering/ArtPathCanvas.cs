using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Geometry;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · um <see cref="IArtCanvas"/> que transforma cada fill e stroke numa malha (<see cref="ArtShape"/>), para a
    /// GPU pintar na ordem: arcos, elipses e curvas viram polígonos com erro de corda até <c>maxChordError</c> px; o
    /// fill triangula cada subcaminho (formas simples, sem autointerseção, como as do Ve e do Se); o stroke é a união
    /// de cápsulas (<see cref="StrokeGeometry"/>, ponta e junção redondas). Só um nível de clip, que vale até o
    /// <see cref="Restore"/> do <see cref="Save"/> anterior a ele.
    /// </summary>
    public sealed class ArtPathCanvas : IArtCanvas
    {
        private const double TwoPi = Math.PI * 2;

        private readonly double _err;
        private readonly List<ArtShape> _shapes = new List<ArtShape>();
        private readonly Stack<State> _saved = new Stack<State>();
        private readonly List<SubPath> _path = new List<SubPath>();
        private State _state = new State { LineWidth = 1, Fill = ArtColor.Rgba(0, 0, 0, 1), Stroke = ArtColor.Rgba(0, 0, 0, 1) };

        public ArtPathCanvas(double maxChordError = .1)
        {
            _err = math.max(1e-3, maxChordError);
        }

        /// <summary>As pinturas, na ordem em que foram feitas.</summary>
        public IReadOnlyList<ArtShape> Shapes => _shapes;

        public double LineWidth
        {
            get => _state.LineWidth;
            set => _state.LineWidth = value;
        }

        public void SetStroke(ArtColor color) => _state.Stroke = color;

        public void SetFill(ArtColor color)
        {
            _state.Fill = color;
            _state.FillGradient = null;
        }

        public void SetFill(ArtGradient gradient) => _state.FillGradient = gradient;

        public ArtGradient CreateRadialGradient(double x0, double y0, double r0, double x1, double y1, double r1)
        {
            var o = _state.Offset;
            return new ArtGradient(new double2(x0, y0) + o, r0, new double2(x1, y1) + o, r1);
        }

        public void Save() => _saved.Push(_state);

        public void Restore()
        {
            if (_saved.Count > 0) _state = _saved.Pop();
        }

        public void Translate(double x, double y) => _state.Offset += new double2(x, y);

        public void BeginPath() => _path.Clear();

        public void MoveTo(double x, double y) => _path.Add(new SubPath(At(x, y)));

        public void LineTo(double x, double y) => Current().Points.Add(At(x, y));

        public void QuadraticCurveTo(double cx, double cy, double x, double y)
        {
            var sub = Current();
            var p0 = sub.Points[sub.Points.Count - 1];
            double2 c = At(cx, cy), p1 = At(x, y);
            var n = Steps(math.length(p0 - 2 * c + p1) / 8);
            for (var i = 1; i <= n; i++)
            {
                var t = (double)i / n;
                sub.Points.Add((1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * c + t * t * p1);
            }
        }

        public void BezierCurveTo(double c1x, double c1y, double c2x, double c2y, double x, double y)
        {
            var sub = Current();
            var p0 = sub.Points[sub.Points.Count - 1];
            double2 c1 = At(c1x, c1y), c2 = At(c2x, c2y), p1 = At(x, y);
            var n = Steps(math.max(math.length(p0 - 2 * c1 + c2), math.length(c1 - 2 * c2 + p1)) * 3 / 4);
            for (var i = 1; i <= n; i++)
            {
                var t = (double)i / n;
                var u = 1 - t;
                sub.Points.Add(u * u * u * p0 + 3 * u * u * t * c1 + 3 * u * t * t * c2 + t * t * t * p1);
            }
        }

        public void Arc(double x, double y, double radius, double startAngle, double endAngle) =>
            Ellipse(x, y, radius, radius, 0, startAngle, endAngle);

        public void Ellipse(double x, double y, double radiusX, double radiusY, double rotation, double startAngle,
            double endAngle)
        {
            // Sentido horário (anticlockwise = false): volta de 2π ou mais vira uma volta; menos que isso, o canvas
            // leva a varredura para [0, 2π).
            var sweep = endAngle - startAngle;
            if (sweep >= TwoPi) sweep = TwoPi;
            else
            {
                sweep %= TwoPi;
                if (sweep < 0) sweep += TwoPi;
            }
            var c = At(x, y);
            double cr = math.cos(rotation), sr = math.sin(rotation);
            double2 Point(double a)
            {
                double px = radiusX * math.cos(a), py = radiusY * math.sin(a);
                return c + new double2(px * cr - py * sr, px * sr + py * cr);
            }

            var r = math.max(radiusX, radiusY);
            var n = (int)math.ceil(sweep / AngleStep(r));
            n = math.max(n, 1);
            var start = Point(startAngle);
            // Com caminho aberto, o arco liga com uma reta a partir do ponto atual; senão abre um subcaminho.
            if (_path.Count == 0 || _path[_path.Count - 1].Closed) _path.Add(new SubPath(start));
            else _path[_path.Count - 1].Points.Add(start);
            var sub = _path[_path.Count - 1];
            for (var i = 1; i <= n; i++) sub.Points.Add(Point(startAngle + sweep * i / n));
        }

        public void ClosePath()
        {
            if (_path.Count == 0) return;
            var last = _path[_path.Count - 1];
            if (last.Closed) return;
            last.Closed = true;
        }

        public void Clip()
        {
            _state.Clip = FillMesh(_path);
        }

        public void Fill() => Emit(FillMesh(_path), true);

        public void Stroke() => Emit(StrokeMesh(_path, _state.LineWidth), false);

        public void FillRect(double x, double y, double width, double height) =>
            Emit(FillMesh(new[] { Rect(x, y, width, height) }), true);

        public void StrokeRect(double x, double y, double width, double height) =>
            Emit(StrokeMesh(new[] { Rect(x, y, width, height) }, _state.LineWidth), false);

        private void Emit(TriangleMesh mesh, bool fill)
        {
            if (mesh.Triangles.Length == 0) return;
            var gradient = fill ? _state.FillGradient : null;
            _shapes.Add(new ArtShape(mesh, fill ? _state.Fill : _state.Stroke, gradient, _state.Clip));
        }

        private SubPath Rect(double x, double y, double w, double h)
        {
            var s = new SubPath(At(x, y)) { Closed = true };
            s.Points.Add(At(x + w, y));
            s.Points.Add(At(x + w, y + h));
            s.Points.Add(At(x, y + h));
            return s;
        }

        private static TriangleMesh FillMesh(IEnumerable<SubPath> path)
        {
            var polys = path.Where(s => s.Points.Count >= 3).Select(s => Dedupe(s.Points, true)).Where(p => p.Length >= 3)
                .ToArray();
            return Triangulator.Triangulate(polys);
        }

        private TriangleMesh StrokeMesh(IEnumerable<SubPath> path, double width)
        {
            var subs = path.ToList();
            var segments = StrokeGeometry.SegmentsFor(width / 2, _err);
            var open = StrokeGeometry.Capsules(subs.Where(s => !s.Closed).Select(s => Dedupe(s.Points, false)), false,
                width, segments);
            var closed = StrokeGeometry.Capsules(subs.Where(s => s.Closed).Select(s => Dedupe(s.Points, true)), true,
                width, segments);
            return Merge(open, closed);
        }

        private static TriangleMesh Merge(TriangleMesh a, TriangleMesh b)
        {
            if (b.Triangles.Length == 0) return a;
            if (a.Triangles.Length == 0) return b;
            var vertices = a.Vertices.Concat(b.Vertices).ToArray();
            var triangles = a.Triangles.Concat(b.Triangles.Select(i => i + a.Vertices.Length)).ToArray();
            return new TriangleMesh(vertices, triangles);
        }

        // Tira pontos repetidos em seguida (e o último igual ao primeiro, se fechado).
        private static double2[] Dedupe(List<double2> pts, bool closed)
        {
            var list = new List<double2>(pts.Count);
            foreach (var p in pts)
                if (list.Count == 0 || math.lengthsq(p - list[list.Count - 1]) > 1e-18) list.Add(p);
            if (closed && list.Count > 1 && math.lengthsq(list[0] - list[list.Count - 1]) <= 1e-18)
                list.RemoveAt(list.Count - 1);
            return list.ToArray();
        }

        private SubPath Current()
        {
            if (_path.Count == 0) throw new InvalidOperationException("Caminho sem ponto inicial (falta MoveTo).");
            var last = _path[_path.Count - 1];
            if (!last.Closed) return last;
            // Depois do closePath, o próximo segmento começa um subcaminho no início do anterior.
            var next = new SubPath(last.Points[0]);
            _path.Add(next);
            return next;
        }

        private double2 At(double x, double y) => new double2(x, y) + _state.Offset;

        // Ângulo por segmento para o erro de corda ficar abaixo do limite: r·(1 − cos(a/2)) ≤ erro.
        private double AngleStep(double r)
        {
            if (r <= _err) return TwoPi / 6;
            return math.max(2 * math.acos(1 - _err / r), TwoPi / 256);
        }

        // Segmentos de uma curva cujo desvio máximo com n segmentos é d / n².
        private int Steps(double d) => math.clamp((int)math.ceil(math.sqrt(d / _err)), 1, 64);

        private struct State
        {
            public double LineWidth;
            public ArtColor Fill;
            public ArtGradient FillGradient;
            public ArtColor Stroke;
            public double2 Offset;
            public TriangleMesh Clip;
        }

        private sealed class SubPath
        {
            public SubPath(double2 start) => Points.Add(start);

            public List<double2> Points { get; } = new List<double2>();

            public bool Closed { get; set; }
        }
    }
}
