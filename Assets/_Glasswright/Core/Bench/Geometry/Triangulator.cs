using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Geometry
{
    /// <summary>
    /// D13 · triangula os polígonos de uma peça para a malha do vidro, por corte de orelhas (ear clipping). Os
    /// polígonos da bancada são simples (sem autointerseção), côncavos às vezes (abas, figuras, arcos), sem furos.
    /// O HTML não triangula: ele recorta o canvas pelo caminho do polígono (Ei, e.clip). A malha cobre a mesma área.
    /// </summary>
    public static class Triangulator
    {
        private const double Eps = 1e-9;

        /// <summary>
        /// Triângulos do polígono, como trios de índices em <paramref name="poly"/>, todos no sentido anti-horário
        /// do plano (x, y) (área com sinal positiva). Vértices colineares ou repetidos podem ficar sem triângulo.
        /// </summary>
        public static int[] Triangulate(IReadOnlyList<double2> poly)
        {
            var n = poly.Count;
            var result = new List<int>(math.max(0, (n - 2) * 3));
            if (n < 3) return result.ToArray();

            var ring = new List<int>(n);
            if (SignedArea(poly) >= 0)
                for (var i = 0; i < n; i++) ring.Add(i);
            else
                for (var i = n - 1; i >= 0; i--) ring.Add(i);

            var guard = 0;
            while (ring.Count > 3 && guard++ < n * n)
            {
                if (ClipEar(poly, ring, result)) continue;
                if (DropDegenerate(poly, ring)) continue;
                // Não sobrou orelha válida (dados quase degenerados): corta o vértice mais convexo para terminar.
                ClipMostConvex(poly, ring, result);
            }
            if (ring.Count == 3 && Cross(poly[ring[0]], poly[ring[1]], poly[ring[2]]) > Eps)
                result.AddRange(new[] { ring[0], ring[1], ring[2] });
            return result.ToArray();
        }

        /// <summary>
        /// A malha de todos os polígonos da peça: vértices em sequência e triângulos com índices nessa lista. Polígono
        /// que se cruza (há regiões assim nos desenhos do HTML, um "laço" pequeno) é dividido nos laços simples antes,
        /// e cada laço é preenchido, como o canvas faz com a regra nonzero.
        /// </summary>
        public static TriangleMesh Triangulate(IReadOnlyList<double2[]> polys)
        {
            var vertices = new List<double2>();
            var triangles = new List<int>();
            foreach (var poly in polys)
                foreach (var loop in SplitSelfIntersections(poly))
                {
                    var offset = vertices.Count;
                    vertices.AddRange(loop);
                    foreach (var i in Triangulate(loop)) triangles.Add(offset + i);
                }
            return new TriangleMesh(vertices.ToArray(), triangles.ToArray());
        }

        /// <summary>
        /// Divide o polígono nos laços simples, cortando em cada cruzamento próprio de duas arestas não vizinhas.
        /// Polígono simples volta inteiro.
        /// </summary>
        public static List<double2[]> SplitSelfIntersections(double2[] poly)
        {
            var result = new List<double2[]>();
            var pending = new Stack<double2[]>();
            pending.Push(poly);
            var guard = 0;
            while (pending.Count > 0)
            {
                var p = pending.Pop();
                if (guard++ > 64)
                {
                    result.Add(p);
                    continue;
                }
                if (FindRepeat(p, out var ri, out var rj))
                {
                    // Dois laços que se tocam num vértice: p[ri..rj-1] e p[rj..] + p[..ri-1].
                    var first = new List<double2>();
                    for (var k = ri; k < rj; k++) first.Add(p[k]);
                    var second = new List<double2>();
                    for (var k = rj; k < p.Length; k++) second.Add(p[k]);
                    for (var k = 0; k < ri; k++) second.Add(p[k]);
                    pending.Push(first.ToArray());
                    pending.Push(second.ToArray());
                    continue;
                }
                if (!FindCrossing(p, out var i, out var j, out var x))
                {
                    result.Add(p);
                    continue;
                }
                // Laço A: x, p[i+1..j]; laço B: x, p[j+1..i] (dando a volta).
                var n = p.Length;
                var a = new List<double2> { x };
                for (var k = i + 1; k <= j; k++) a.Add(p[k]);
                var b = new List<double2> { x };
                for (var k = j + 1; k != i + 1; k = (k + 1) % n) b.Add(p[k % n]);
                pending.Push(a.ToArray());
                pending.Push(b.ToArray());
            }
            return result;
        }

        /// <summary>Um vértice que aparece duas vezes, sem ser vizinho de si mesmo (laços que se tocam num ponto).</summary>
        private static bool FindRepeat(double2[] p, out int i, out int j)
        {
            var n = p.Length;
            for (i = 0; i < n; i++)
                for (j = i + 2; j < n; j++)
                {
                    if (i == 0 && j == n - 1) continue;
                    if (p[i].Equals(p[j])) return true;
                }
            i = j = 0;
            return false;
        }

        /// <summary>Primeiro cruzamento próprio entre as arestas i→i+1 e j→j+1 (i &lt; j, não vizinhas).</summary>
        private static bool FindCrossing(double2[] p, out int i, out int j, out double2 x)
        {
            var n = p.Length;
            for (i = 0; i < n; i++)
                for (j = i + 2; j < n; j++)
                {
                    if (i == 0 && j == n - 1) continue;
                    double2 a = p[i], b = p[i + 1], c = p[j], d = p[(j + 1) % n];
                    double d1 = Cross(c, d, a), d2 = Cross(c, d, b), d3 = Cross(a, b, c), d4 = Cross(a, b, d);
                    if (d1 * d2 < 0 && d3 * d4 < 0)
                    {
                        var t = d1 / (d1 - d2);
                        x = new double2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
                        return true;
                    }
                }
            i = j = 0;
            x = default;
            return false;
        }

        private static bool ClipEar(IReadOnlyList<double2> p, List<int> ring, List<int> result)
        {
            var m = ring.Count;
            for (var k = 0; k < m; k++)
            {
                int a = ring[(k + m - 1) % m], b = ring[k], c = ring[(k + 1) % m];
                if (Cross(p[a], p[b], p[c]) <= Eps) continue;
                if (AnyInside(p, ring, a, b, c)) continue;
                result.Add(a);
                result.Add(b);
                result.Add(c);
                ring.RemoveAt(k);
                return true;
            }
            return false;
        }

        /// <summary>Tira um vértice colinear com os vizinhos (ou repetido), que não forma triângulo.</summary>
        private static bool DropDegenerate(IReadOnlyList<double2> p, List<int> ring)
        {
            var m = ring.Count;
            for (var k = 0; k < m; k++)
            {
                int a = ring[(k + m - 1) % m], b = ring[k], c = ring[(k + 1) % m];
                if (math.abs(Cross(p[a], p[b], p[c])) <= Eps)
                {
                    ring.RemoveAt(k);
                    return true;
                }
            }
            return false;
        }

        private static void ClipMostConvex(IReadOnlyList<double2> p, List<int> ring, List<int> result)
        {
            var m = ring.Count;
            var best = 0;
            var bestCross = double.NegativeInfinity;
            for (var k = 0; k < m; k++)
            {
                var cr = Cross(p[ring[(k + m - 1) % m]], p[ring[k]], p[ring[(k + 1) % m]]);
                if (cr > bestCross) { bestCross = cr; best = k; }
            }
            if (bestCross > Eps)
            {
                result.Add(ring[(best + m - 1) % m]);
                result.Add(ring[best]);
                result.Add(ring[(best + 1) % m]);
            }
            ring.RemoveAt(best);
        }

        /// <summary>Algum outro vértice do anel dentro (ou na borda) do triângulo abc.</summary>
        private static bool AnyInside(IReadOnlyList<double2> p, List<int> ring, int a, int b, int c)
        {
            double2 pa = p[a], pb = p[b], pc = p[c];
            foreach (var i in ring)
            {
                if (i == a || i == b || i == c) continue;
                var q = p[i];
                if (q.Equals(pa) || q.Equals(pb) || q.Equals(pc)) continue;
                if (Cross(pa, pb, q) >= -Eps && Cross(pb, pc, q) >= -Eps && Cross(pc, pa, q) >= -Eps) return true;
            }
            return false;
        }

        private static double Cross(double2 a, double2 b, double2 c) =>
            (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        private static double SignedArea(IReadOnlyList<double2> p)
        {
            var s = 0.0;
            for (int i = 0, n = p.Count; i < n; i++)
            {
                var a = p[i];
                var b = p[(i + 1) % n];
                s += a.x * b.y - b.x * a.y;
            }
            return s / 2;
        }
    }
}
