using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// Operações de polígono dos geradores de corte, portadas da bancada do HTML. Pontos em px do desenho
    /// (y para baixo), em double como no JS.
    /// </summary>
    public static class Polygons
    {
        /// <summary>Área com sinal (fórmula do laço). HTML: Oa.</summary>
        public static double SignedArea(IReadOnlyList<double2> p)
        {
            var a = 0.0;
            for (int i = 0, n = p.Count; i < n; i++)
            {
                var r = p[i];
                var s = p[(i + 1) % n];
                a += r.x * s.y - s.x * r.y;
            }
            return a / 2;
        }

        /// <summary>Área absoluta. HTML: M1.</summary>
        public static double Area(IReadOnlyList<double2> p) => math.abs(SignedArea(p));

        /// <summary>Arredonda a 0,1 como o JS: Math.round(x·10)/10. HTML: Y1.</summary>
        public static double Round1(double x) => math.floor(x * 10 + 0.5) / 10;

        /// <summary>Centroide do polígono; degenerado (área ~0) vira a média dos pontos. HTML: M4.</summary>
        public static double2 Centroid(IReadOnlyList<double2> e)
        {
            double a = 0, o = 0, t = 0;
            for (int r = 0, s = e.Count; r < s; r++)
            {
                var i = e[r];
                var n = e[(r + 1) % s];
                var c = i.x * n.y - n.x * i.y;
                a += c;
                o += (i.x + n.x) * c;
                t += (i.y + n.y) * c;
            }
            if (math.abs(a) < 1e-9)
            {
                double sx = 0, sy = 0;
                foreach (var p in e) { sx += p.x; sy += p.y; }
                return new double2(sx / e.Count, sy / e.Count);
            }
            return new double2(o / (3 * a), t / (3 * a));
        }

        /// <summary>Distância do ponto (x, y) ao segmento (ax, ay)–(bx, by). HTML: C4.</summary>
        public static double DistanceToSegment(double x, double y, double ax, double ay, double bx, double by)
        {
            double i = bx - ax, n = by - ay, c = i * i + n * n;
            var l = c != 0 ? ((x - ax) * i + (y - ay) * n) / c : 0;
            l = l < 0 ? 0 : l > 1 ? 1 : l;
            return Hypot(x - (ax + l * i), y - (ay + l * n));
        }

        /// <summary>Ponto dentro do polígono, pela regra par-ímpar. HTML: o3.</summary>
        public static bool Contains(IReadOnlyList<double2> p, double x, double y)
        {
            var inside = false;
            for (int r = 0, s = p.Count - 1; r < p.Count; s = r++)
            {
                double i = p[r].x, n = p[r].y, c = p[s].x, l = p[s].y;
                if (n > y != l > y && x < (c - i) * (y - n) / (l - n) + i) inside = !inside;
            }
            return inside;
        }

        /// <summary>Comprimento do vetor. HTML: Math.hypot(x, y).</summary>
        public static double Hypot(double x, double y) => math.sqrt(x * x + y * y);

        /// <summary>
        /// Semiplanos das arestas, já normalizados: para cada aresta, (a, b, c) com a·x + b·y + c = distância
        /// assinada até a aresta, positiva do lado de dentro. HTML: Ds(poligono, sentido).
        /// </summary>
        public static double[] EdgePlanes(IReadOnlyList<double2> p, double sign)
        {
            var o = new double[p.Count * 3];
            for (int t = 0, r = p.Count; t < r; t++)
            {
                var s = p[t];
                var i = p[(t + 1) % r];
                double n = i.x - s.x, c = i.y - s.y;
                var l = Hypot(n, c);
                if (l == 0) l = 1;
                double d = -c * sign / l, m = n * sign / l;
                o[t * 3] = d;
                o[t * 3 + 1] = m;
                o[t * 3 + 2] = -(d * s.x + m * s.y);
            }
            return o;
        }

        /// <summary>
        /// O ponto está dentro do polígono convexo dos semiplanos, a pelo menos <paramref name="margin"/> px de
        /// cada aresta. HTML: b0(ponto, poligono, sentido, margem).
        /// </summary>
        public static bool IsInside(double2 pt, double[] planes, double margin = 0)
        {
            for (var n = 0; n < planes.Length; n += 3)
                if (planes[n] * pt.x + planes[n + 1] * pt.y + planes[n + 2] < margin) return false;
            return true;
        }

        /// <summary>
        /// Recorta o polígono pelo polígono convexo <paramref name="clip"/> (Sutherland–Hodgman) e limpa o
        /// resultado. HTML: g0(sujeito, recorte, sentido).
        /// </summary>
        public static double2[] Clip(IReadOnlyList<double2> subject, IReadOnlyList<double2> clip, double sign)
        {
            var t = new List<double2>(subject);
            for (int r = 0, s = clip.Count; r < s && t.Count > 0; r++)
            {
                var i = clip[r];
                var n = clip[(r + 1) % s];
                double c = n.x - i.x, l = n.y - i.y;
                var m = t;
                t = new List<double2>(m.Count + 4);
                for (int h = 0, g = m.Count; h < g; h++)
                {
                    var b = m[h];
                    var y = m[(h + g - 1) % g];
                    var x = (c * (b.y - i.y) - l * (b.x - i.x)) * sign;
                    var mm = (c * (y.y - i.y) - l * (y.x - i.x)) * sign;
                    if (x >= 0)
                    {
                        if (mm < 0)
                        {
                            var v = mm / (mm - x);
                            t.Add(new double2(y.x + (b.x - y.x) * v, y.y + (b.y - y.y) * v));
                        }
                        t.Add(b);
                    }
                    else if (mm >= 0)
                    {
                        var v = mm / (mm - x);
                        t.Add(new double2(y.x + (b.x - y.x) * v, y.y + (b.y - y.y) * v));
                    }
                }
            }
            return Clean(t);
        }

        /// <summary>
        /// Tira pontos repetidos (até <paramref name="eps"/> px), o fechamento duplicado e os pontos colineares;
        /// arredonda a 0,1. Menos de 3 pontos vira polígono vazio. HTML: Ra(pontos, a = .05).
        /// </summary>
        public static double2[] Clean(IReadOnlyList<double2> e, double eps = 0.05)
        {
            var o = new List<double2>(e.Count);
            foreach (var r in e)
            {
                if (o.Count == 0) { o.Add(r); continue; }
                var s = o[o.Count - 1];
                if (math.abs(s.x - r.x) > eps || math.abs(s.y - r.y) > eps) o.Add(r);
            }
            while (o.Count > 1 && math.abs(o[0].x - o[o.Count - 1].x) <= eps && math.abs(o[0].y - o[o.Count - 1].y) <= eps)
                o.RemoveAt(o.Count - 1);

            var t = new List<double2>(o.Count);
            for (int r = 0, s = o.Count; r < s; r++)
            {
                var i = o[(r + s - 1) % s];
                var n = o[r];
                var c = o[(r + 1) % s];
                var l = (n.x - i.x) * (c.y - n.y) - (n.y - i.y) * (c.x - n.x);
                if (math.abs(l) > 1e-4 * (Hypot(n.x - i.x, n.y - i.y) + Hypot(c.x - n.x, c.y - n.y) + 1e-9)) t.Add(n);
            }
            if (t.Count < 3) return System.Array.Empty<double2>();
            var res = new double2[t.Count];
            for (var k = 0; k < t.Count; k++) res[k] = new double2(Round1(t[k].x), Round1(t[k].y));
            return res;
        }
    }
}
