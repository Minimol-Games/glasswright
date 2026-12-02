using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// D12 · corte de estrutura: primeiro se monta o chumbo, em painéis de uma grade de ~12 retângulos, e depois o
    /// vidro, com as peças do corte de chumbo. Cada painel leva as linhas da rede de chumbo que caem nele.
    /// HTML: bancada Qs (com Ns e Rs).
    /// </summary>
    public static class StructureCut
    {
        /// <summary>Tamanho da célula do índice espacial da rede, em px. HTML: Ns, a = 6.</summary>
        private const double Bucket = 6;

        public static StructureCutResult Generate(StainedGlass glass)
        {
            var pieces = LeadCut.Generate(glass);
            var network = Network(glass);
            double t = glass.Width, r = glass.Height;
            var cols = (int)math.max(2, math.floor(math.sqrt(12 * t / r) + 0.5));
            var rows = (int)math.max(2, math.floor(12.0 / cols + 0.5));
            var panels = new List<LeadPanel>();
            for (var c = 0; c < rows; c++)
                for (var l = 0; l < cols; l++)
                {
                    double x0 = l * t / cols - 0.01, y0 = c * r / rows - 0.01, x1 = (l + 1) * t / cols + 0.01, y1 = (c + 1) * r / rows + 0.01;
                    var lines = new List<double2[]>();
                    var length = 0.0;
                    foreach (var chain in network)
                    {
                        List<double2> cur = null;
                        foreach (var seg in chain)
                        {
                            if (!ClipSegment(seg.x, seg.y, seg.z, seg.w, x0, y0, x1, y1, out var cl))
                            {
                                if (cur != null) { lines.Add(cur.ToArray()); cur = null; }
                                continue;
                            }
                            var e = new double2(Polygons.Round1(cl.x), Polygons.Round1(cl.y));
                            var w = new double2(Polygons.Round1(cl.z), Polygons.Round1(cl.w));
                            length += Polygons.Hypot(cl.z - cl.x, cl.w - cl.y);
                            if (cur != null)
                            {
                                var b = cur[cur.Count - 1];
                                if (math.abs(b.x - e.x) < 0.15 && math.abs(b.y - e.y) < 0.15) { cur.Add(w); continue; }
                                lines.Add(cur.ToArray());
                            }
                            cur = new List<double2> { e, w };
                        }
                        if (cur != null) lines.Add(cur.ToArray());
                    }
                    if (length >= 10) panels.Add(new LeadPanel(lines.FindAll(x => x.Length >= 2)));
                }
            return new StructureCutResult(cols, rows, panels, pieces);
        }

        /// <summary>
        /// A rede de chumbo: as bordas da silhueta e das regiões, em cadeias de segmentos (x0, y0, x1, y1), sem
        /// segmentos de menos de 0,05 px nem os que já estão na rede (meio e pontas a menos de 1,4 px de um segmento
        /// anterior); um segmento repetido quebra a cadeia. HTML: Ns.
        /// </summary>
        internal static List<List<double4>> Network(StainedGlass glass)
        {
            var index = new Dictionary<(long, long), List<double4>>();
            (long, long) Key(double x, double y) => ((long)math.floor(x / Bucket), (long)math.floor(y / Bucket));
            void Put((long, long) k, double4 seg)
            {
                if (!index.TryGetValue(k, out var list)) index[k] = list = new List<double4>();
                list.Add(seg);
            }
            bool Covered(double x, double y)
            {
                var (d, m) = Key(x, y);
                for (var h = -1; h <= 1; h++)
                    for (var g = -1; g <= 1; g++)
                        if (index.TryGetValue((d + h, m + g), out var list))
                            foreach (var b in list)
                                if (DistanceToSegment(x, y, b.x, b.y, b.z, b.w) < 1.4) return true;
                return false;
            }

            var rings = new List<double2[]> { glass.Silhouette };
            foreach (var reg in glass.Regions) rings.Add(reg.Points);
            var chains = new List<List<double4>>();
            foreach (var ring in rings)
            {
                var chain = new List<double4>();
                for (int d = 0, m = ring.Length; d < m; d++)
                {
                    var h = ring[d];
                    var g = ring[(d + 1) % m];
                    double bx = (h.x + g.x) / 2, by = (h.y + g.y) / 2;
                    if (Polygons.Hypot(g.x - h.x, g.y - h.y) < 0.05) continue;
                    if (Covered(bx, by) && Covered(h.x, h.y) && Covered(g.x, g.y))
                    {
                        if (chain.Count > 0) { chains.Add(chain); chain = new List<double4>(); }
                        continue;
                    }
                    var seg = new double4(h.x, h.y, g.x, g.y);
                    var mid = Key(bx, by);
                    Put(mid, seg);
                    foreach (var p in new[] { h, g })
                    {
                        var k = Key(p.x, p.y);
                        if (k != mid) Put(k, seg);
                    }
                    chain.Add(seg);
                }
                if (chain.Count > 0) chains.Add(chain);
            }
            return chains;
        }

        /// <summary>Recorta o segmento pelo retângulo (Liang–Barsky); false se fica fora ou some. HTML: Rs.</summary>
        private static bool ClipSegment(double e, double a, double o, double t, double r, double s, double i, double n, out double4 clipped)
        {
            clipped = default;
            double c = 0, l = 1, d = o - e, m = t - a;
            var tests = new[] { (-d, e - r), (d, i - e), (-m, a - s), (m, n - a) };
            foreach (var (h, g) in tests)
            {
                if (math.abs(h) < 1e-12)
                {
                    if (g < 0) return false;
                    continue;
                }
                var b = g / h;
                if (h < 0)
                {
                    if (b > l) return false;
                    if (b > c) c = b;
                }
                else
                {
                    if (b < c) return false;
                    if (b < l) l = b;
                }
            }
            if (l - c < 1e-9) return false;
            clipped = new double4(e + d * c, a + m * c, e + d * l, a + m * l);
            return true;
        }

        /// <summary>Distância do ponto (e, a) ao segmento (o, t)–(r, s). HTML: C4.</summary>
        private static double DistanceToSegment(double e, double a, double o, double t, double r, double s)
        {
            double i = r - o, n = s - t, c = i * i + n * n;
            var l = c != 0 ? ((e - o) * i + (a - t) * n) / c : 0;
            l = l < 0 ? 0 : l > 1 ? 1 : l;
            double d = o + l * i, m = t + l * n;
            return Polygons.Hypot(e - d, a - m);
        }
    }
}
