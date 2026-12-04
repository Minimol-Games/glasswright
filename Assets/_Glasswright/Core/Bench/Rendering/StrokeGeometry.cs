using System.Collections.Generic;
using Glasswright.Core.Bench.Geometry;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · malha de um traço de canvas com junção e ponta redondas (lineJoin/lineCap "round"), como o HTML desenha o
    /// chumbo, a moldura e a grisalha. A área de um traço assim é a união de "cápsulas": um retângulo por segmento e
    /// um disco em cada vértice. Os triângulos se sobrepõem; a view desenha com stencil para cada pixel receber a
    /// cor uma vez só, como o canvas faz com um caminho.
    /// </summary>
    public static class StrokeGeometry
    {
        /// <summary>
        /// Cápsulas de todos os caminhos, com largura total <paramref name="width"/> (o lineWidth do canvas).
        /// <paramref name="closed"/> liga o último vértice ao primeiro (closePath). <paramref name="circleSegments"/>
        /// é o número de lados de cada disco (no mínimo 6). Triângulos anti-horários no plano (x, y).
        /// </summary>
        public static TriangleMesh Capsules(IEnumerable<double2[]> paths, bool closed, double width, int circleSegments)
        {
            var vertices = new List<double2>();
            var triangles = new List<int>();
            var r = width / 2;
            if (r <= 0) return new TriangleMesh(vertices.ToArray(), triangles.ToArray());
            var n = math.max(6, circleSegments);
            foreach (var path in paths)
            {
                if (path == null || path.Length == 0) continue;
                var count = closed ? path.Length : path.Length - 1;
                for (var i = 0; i < count; i++) AddSegment(vertices, triangles, path[i], path[(i + 1) % path.Length], r);
                foreach (var p in path) AddDisc(vertices, triangles, p, r, n);
            }
            return new TriangleMesh(vertices.ToArray(), triangles.ToArray());
        }

        /// <summary>
        /// Um segmento com ponta reta (lineCap "butt", o padrão do canvas): só o retângulo, sem os discos.
        /// </summary>
        public static TriangleMesh Line(double2 a, double2 b, double width)
        {
            var vertices = new List<double2>();
            var triangles = new List<int>();
            if (width > 0) AddSegment(vertices, triangles, a, b, width / 2);
            return new TriangleMesh(vertices.ToArray(), triangles.ToArray());
        }

        /// <summary>
        /// Caminhos abertos com ponta reta (lineCap "butt") e junção redonda: um retângulo por segmento e um disco só
        /// nos vértices do meio. Serve aos traços tracejados (<see cref="Dashes"/>); o canvas junta em quina (miter),
        /// o que num traço fino não se vê.
        /// </summary>
        public static TriangleMesh Polylines(IEnumerable<double2[]> paths, double width, int circleSegments)
        {
            var vertices = new List<double2>();
            var triangles = new List<int>();
            var r = width / 2;
            if (r <= 0) return new TriangleMesh(vertices.ToArray(), triangles.ToArray());
            var n = math.max(6, circleSegments);
            foreach (var path in paths)
            {
                if (path == null || path.Length < 2) continue;
                for (var i = 0; i + 1 < path.Length; i++) AddSegment(vertices, triangles, path[i], path[i + 1], r);
                for (var i = 1; i + 1 < path.Length; i++) AddDisc(vertices, triangles, path[i], r, n);
            }
            return new TriangleMesh(vertices.ToArray(), triangles.ToArray());
        }

        /// <summary>
        /// Os traços de um caminho tracejado (HTML: setLineDash([<paramref name="on"/>, <paramref name="off"/>])):
        /// o padrão começa no primeiro ponto e segue pelas quinas; com <paramref name="closed"/> segue também pelo lado
        /// que fecha, e o último traço não se junta ao primeiro. Cada traço é um caminho aberto, com os vértices do
        /// caminho que ele dobra.
        /// </summary>
        public static List<double2[]> Dashes(IReadOnlyList<double2> path, bool closed, double on, double off)
        {
            var dashes = new List<double2[]>();
            if (path == null || path.Count < 2 || on <= 0) return dashes;
            var period = on + math.max(0, off);
            var count = closed ? path.Count : path.Count - 1;
            var current = new List<double2>();
            double walked = 0; // comprimento já percorrido no começo do lado
            for (var i = 0; i < count; i++)
            {
                double2 a = path[i], b = path[(i + 1) % path.Count];
                var len = math.length(b - a);
                if (len <= 0) continue;
                var t = 0.0;
                while (t < len)
                {
                    var phase = (walked + t) % period;
                    var drawing = phase < on;
                    var step = math.min(len - t, drawing ? on - phase : period - phase);
                    if (drawing)
                    {
                        var p0 = a + (b - a) * (t / len);
                        if (current.Count == 0) current.Add(p0);
                        current.Add(a + (b - a) * ((t + step) / len));
                        if (math.abs(phase + step - on) < 1e-9)
                        {
                            dashes.Add(current.ToArray());
                            current.Clear();
                        }
                    }
                    t += step;
                }
                walked += len;
            }
            if (current.Count > 1) dashes.Add(current.ToArray());
            return dashes;
        }

        /// <summary>Lados de disco para o erro de corda ficar abaixo de <paramref name="maxError"/> (mesma unidade do raio).</summary>
        public static int SegmentsFor(double radius, double maxError)
        {
            if (radius <= maxError) return 6;
            var step = 2 * math.acos(1 - maxError / radius);
            return math.clamp((int)math.ceil(2 * math.PI_DBL / step), 6, 64);
        }

        private static void AddSegment(List<double2> v, List<int> t, double2 a, double2 b, double r)
        {
            double dx = b.x - a.x, dy = b.y - a.y, len = math.sqrt(dx * dx + dy * dy);
            if (len <= 0) return;
            // Normal à esquerda de a→b; a ordem dos vértices deixa os dois triângulos anti-horários.
            double nx = -dy / len * r, ny = dx / len * r;
            var o = v.Count;
            v.Add(new double2(a.x - nx, a.y - ny));
            v.Add(new double2(b.x - nx, b.y - ny));
            v.Add(new double2(b.x + nx, b.y + ny));
            v.Add(new double2(a.x + nx, a.y + ny));
            t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
        }

        private static void AddDisc(List<double2> v, List<int> t, double2 c, double r, int n)
        {
            // Polígono circunscrito (apótema = r): o disco nunca fica menor que o traço do canvas.
            var R = r / math.cos(math.PI_DBL / n);
            var o = v.Count;
            v.Add(c);
            for (var i = 0; i < n; i++)
            {
                var ang = 2 * math.PI_DBL * i / n;
                v.Add(new double2(c.x + R * math.cos(ang), c.y + R * math.sin(ang)));
            }
            for (var i = 0; i < n; i++) t.AddRange(new[] { o, o + 1 + i, o + 1 + (i + 1) % n });
        }
    }
}
