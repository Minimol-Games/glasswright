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
