using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// D12 · corte de chumbo: as peças seguem o chumbo do desenho. Cada peça é uma região ou um grupo de regiões
    /// vizinhas; regiões pequenas ou finas demais se juntam à vizinha com quem dividem mais chumbo. Os desenhos da v10
    /// marcados como fixos têm uma peça por região. As peças saem em linhas de 40 px, de cima para baixo e da esquerda
    /// para a direita. HTML: bancada Ja (com Wa, Ua e gw10_grupos).
    /// </summary>
    public static class LeadCut
    {
        /// <summary>Distância máxima entre bordas de regiões vizinhas, em px do desenho. HTML: Ua, t = 1,3.</summary>
        private const double Touch = 1.3;

        public static IReadOnlyList<CutPiece> Generate(StainedGlass glass)
        {
            var regions = glass.Regions;
            var groups = glass.OnePiecePerRegion ? FixedGroups(glass) : MergedGroups(glass);
            return groups.Select(g => new CutPiece(g.Select(r => regions[r].Points).ToArray(), regions: g)).ToList();
        }

        /// <summary>Uma peça por região, ordenadas pelo centroide. HTML: gw10_grupos com v10.fixo.</summary>
        private static List<List<int>> FixedGroups(StainedGlass glass)
        {
            var groups = Enumerable.Range(0, glass.Regions.Count).Select(i => new List<int> { i }).ToList();
            return SortByRows(groups, g => Polygons.Centroid(glass.Regions[g[0]].Points));
        }

        /// <summary>
        /// Junta as regiões pequenas ou finas à vizinha com mais chumbo em comum (pesado pela área dela) até nenhuma
        /// ficar abaixo dos limites. HTML: Wa (ftxA_mergeChumbo só age no V03, que é fixo, e por isso não entra).
        /// </summary>
        private static List<List<int>> MergedGroups(StainedGlass glass)
        {
            var a = glass.Regions;
            var o = a.Count;
            var scale = math.min(760 / glass.Width, 760 / glass.Height); // HTML: Ia
            var area = a.Select(r => Polygons.Area(r.Points)).ToArray();
            var perimeter = a.Select(r => Perimeter(r.Points)).ToArray();
            var sorted = area.OrderBy(x => x).ToArray();
            var median = sorted[o / 2];
            var side = 28 / scale;
            var minArea = math.max(0.3 * median, side * side); // HTML: (28/t)**2
            var minWidth = 15 / scale;

            // Vizinhas de cada região, na ordem em que o HTML as insere (pares i < j em ordem crescente).
            var neighbors = Enumerable.Range(0, o).Select(_ => new List<(int Region, double Lead)>()).ToArray();
            foreach (var (i, j, lead) in Adjacency(glass))
            {
                neighbors[i].Add((j, lead));
                neighbors[j].Add((i, lead));
            }

            var owner = Enumerable.Range(0, o).ToArray();
            var members = Enumerable.Range(0, o).Select(i => new List<int> { i }).ToArray();
            var alive = Enumerable.Repeat(true, o).ToArray();
            var gArea = (double[])area.Clone();
            var gPerimeter = (double[])perimeter.Clone();
            var isolated = new HashSet<int>();

            double Shared(int z, int c)
            {
                var e = 0.0;
                foreach (var w in members[z])
                    foreach (var (b, k) in neighbors[w])
                        if (owner[b] == c) e += k;
                return e;
            }
            double Fitness(int z) => math.min(gArea[z] / minArea, 2 * gArea[z] / gPerimeter[z] / minWidth);

            while (true)
            {
                int z = -1;
                double best = 1;
                for (var p = 0; p < o; p++)
                {
                    if (!alive[p] || isolated.Contains(p)) continue;
                    var f = Fitness(p);
                    if (f < best) { best = f; z = p; }
                }
                if (z < 0) break;

                var around = new List<int>();
                var seen = new HashSet<int>();
                foreach (var p in members[z])
                    foreach (var (i, _) in neighbors[p])
                        if (owner[i] != z && seen.Add(owner[i])) around.Add(owner[i]);
                int w2 = -1;
                double score = 0;
                foreach (var p in around)
                {
                    var s = Shared(z, p) / math.sqrt(gArea[p]);
                    if (s > score) { score = s; w2 = p; }
                }
                if (w2 < 0) { isolated.Add(z); continue; }

                var k2 = Shared(z, w2);
                foreach (var p in members[z]) { owner[p] = w2; members[w2].Add(p); }
                gArea[w2] += gArea[z];
                gPerimeter[w2] = gPerimeter[w2] + gPerimeter[z] - 2 * k2;
                alive[z] = false;
                members[z] = new List<int>();
            }

            var groups = Enumerable.Range(0, o).Where(i => alive[i] && members[i].Count > 0).Select(i => members[i]).ToList();
            return SortByRows(groups, g =>
            {
                double cx = 0, cy = 0, w = 0;
                foreach (var b in g)
                {
                    var c = Polygons.Centroid(a[b].Points);
                    cx += c.x * area[b];
                    cy += c.y * area[b];
                    w += area[b];
                }
                return new double2(cx / w, cy / w);
            });
        }

        /// <summary>
        /// Ordena em linhas de 40 px pelo centro e, na linha, por x; estável como o sort do JS.
        /// HTML: sort((a, b) =&gt; round(a.y / 40) - round(b.y / 40) || a.x - b.x).
        /// </summary>
        private static List<List<int>> SortByRows(List<List<int>> groups, System.Func<List<int>, double2> center)
        {
            var keyed = groups.Select(g => (Group: g, Center: center(g))).ToList();
            return keyed.OrderBy(x => math.floor(x.Center.y / 40 + 0.5)).ThenBy(x => x.Center.x).Select(x => x.Group).ToList();
        }

        /// <summary>
        /// Pares de regiões vizinhas (i &lt; j) e o comprimento de chumbo que dividem: soma das bordas de i cujo meio
        /// fica a até 1,3 px de uma borda de j; só conta acima de 1,5 px. HTML: Ua.
        /// </summary>
        internal static List<(int I, int J, double Lead)> Adjacency(StainedGlass glass)
        {
            var a = glass.Regions;
            var o = a.Count;
            var boxes = a.Select(r => Box(r.Points)).ToArray();
            var result = new List<(int, int, double)>();
            for (var i = 0; i < o; i++)
                for (var n = i + 1; n < o; n++)
                {
                    var c = boxes[i];
                    var l = boxes[n];
                    if (c.x0 > l.x1 + Touch || l.x0 > c.x1 + Touch || c.y0 > l.y1 + Touch || l.y0 > c.y1 + Touch) continue;
                    var d = a[i].Points;
                    var m = a[n].Points;
                    var h = 0.0;
                    for (var g = 0; g < d.Length; g++)
                    {
                        var b = d[g];
                        var y = d[(g + 1) % d.Length];
                        double x = (b.x + y.x) / 2, mm = (b.y + y.y) / 2, v = double.PositiveInfinity;
                        for (var vv = 0; vv < m.Length && v > Touch; vv++)
                        {
                            var s = m[vv];
                            var z = m[(vv + 1) % m.Length];
                            v = math.min(v, DistanceToSegment(x, mm, s.x, s.y, z.x, z.y));
                        }
                        if (v <= Touch) h += Polygons.Hypot(y.x - b.x, y.y - b.y);
                    }
                    if (h > 1.5) result.Add((i, n, h));
                }
            return result;
        }

        private static double Perimeter(double2[] p)
        {
            var c = 0.0;
            for (var e = 0; e < p.Length; e++)
            {
                var w = p[e];
                var b = p[(e + 1) % p.Length];
                c += Polygons.Hypot(b.x - w.x, b.y - w.y);
            }
            return c;
        }

        private static (double x0, double y0, double x1, double y1) Box(double2[] p)
        {
            double x0 = double.PositiveInfinity, y0 = double.PositiveInfinity, x1 = double.NegativeInfinity, y1 = double.NegativeInfinity;
            foreach (var q in p)
            {
                if (q.x < x0) x0 = q.x;
                if (q.y < y0) y0 = q.y;
                if (q.x > x1) x1 = q.x;
                if (q.y > y1) y1 = q.y;
            }
            return (x0, y0, x1, y1);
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
