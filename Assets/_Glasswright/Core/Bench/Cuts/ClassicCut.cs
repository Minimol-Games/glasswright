using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// D12 · corte clássico: uma grade de células com abas nas bordas internas, recortada pela silhueta.
    /// Células pouco cobertas pela silhueta se juntam à vizinha mais cheia. HTML: bancada qs (com Qa, ks, js, Ps).
    /// Com <c>figures</c>, liga as peças figurativas (opção mesa.figuras; <see cref="ClassicFigures"/>).
    /// </summary>
    public static class ClassicCut
    {
        /// <summary>Limiares de cobertura testados primeiro, em ordem. HTML: Qa.</summary>
        private static readonly double[] Thresholds = { 0.25, 0.2, 0.3, 0.35, 0.15, 0.4 };

        public static ClassicCutResult Generate(StainedGlass glass, int size, FigureSet figures = null)
        {
            var grid = ChooseGrid(glass, size);
            int t = grid.Columns, r = grid.Rows;
            double s = glass.Width, i = glass.Height, n = s / t, c = i / r, l = math.min(n, c);
            var sil = glass.Silhouette;
            var planes = Polygons.EdgePlanes(sil, glass.SilhouetteSign);
            var h = new CutRandom(CutHash.ClassicSeed(glass.Id, size));
            var seeds = MergeCells(grid);
            var margin = 0.1 * l;

            // Bordas internas: horizontais (linha por linha) e depois verticais, nesta ordem, porque o gerador
            // aleatório é consumido em sequência. HTML: qs, x e M.
            double2[] Edge(double2 a, double2 b)
            {
                var dir = h.Next() < 0.5 ? -1 : 1;
                var w = h.NextInt(1 << 30);
                foreach (var side in new[] { dir, -dir })
                {
                    var k = Tab(a, b, side, l, new CutRandom(unchecked((uint)w)));
                    var ok = true;
                    for (var p = 1; p < k.Length - 1; p++)
                        if (!Polygons.IsInside(k[p], planes, margin)) { ok = false; break; }
                    if (ok) return k;
                }
                return new[] { a, b };
            }

            var horiz = new double2[r - 1][][];
            for (var z = 0; z < r - 1; z++)
            {
                horiz[z] = new double2[t][];
                var e = (z + 1) * c;
                for (var col = 0; col < t; col++) horiz[z][col] = Edge(new double2(col * n, e), new double2((col + 1) * n, e));
            }
            var vert = new double2[r][][];
            for (var z = 0; z < r; z++)
            {
                vert[z] = new double2[t - 1][];
                for (var col = 0; col < t - 1; col++)
                {
                    var e = (col + 1) * n;
                    vert[z][col] = Edge(new double2(e, z * c), new double2(e, (z + 1) * c));
                }
            }

            // As 4 bordas de uma célula, no sentido horário, com os cantos de saída e chegada e a célula vizinha.
            int Corner(int row, int col) => row * (t + 1) + col;
            CellEdge[] CellEdges(int z, int col)
            {
                double x0 = col * n, y0 = z * c, x1 = (col + 1) * n, y1 = (z + 1) * c;
                return new[]
                {
                    new CellEdge(z > 0 ? horiz[z - 1][col] : new[] { new double2(x0, y0), new double2(x1, y0) },
                        Corner(z, col), Corner(z, col + 1), z > 0 ? (z - 1) * t + col : -1),
                    new CellEdge(col < t - 1 ? vert[z][col] : new[] { new double2(x1, y0), new double2(x1, y1) },
                        Corner(z, col + 1), Corner(z + 1, col + 1), col < t - 1 ? z * t + col + 1 : -1),
                    new CellEdge(z < r - 1 ? Reversed(horiz[z][col]) : new[] { new double2(x1, y1), new double2(x0, y1) },
                        Corner(z + 1, col + 1), Corner(z + 1, col), z < r - 1 ? (z + 1) * t + col : -1),
                    new CellEdge(col > 0 ? Reversed(vert[z][col - 1]) : new[] { new double2(x0, y1), new double2(x0, y0) },
                        Corner(z + 1, col), Corner(z, col), col > 0 ? z * t + col - 1 : -1),
                };
            }

            var groups = new SortedDictionary<int, List<int>>();
            for (var z = 0; z < t * r; z++)
            {
                if (seeds[z] < 0) continue;
                if (!groups.TryGetValue(seeds[z], out var list)) groups[seeds[z]] = list = new List<int>();
                list.Add(z);
            }

            var pieces = new List<CutPiece>();
            foreach (var (seed, cells) in groups.Select(kv => (kv.Key, kv.Value)))
            {
                var inGroup = new HashSet<int>(cells);
                var outline = new List<CellEdge>();
                foreach (var w in cells)
                    foreach (var e in CellEdges(w / t, w % t))
                        if (!inGroup.Contains(e.Neighbor)) outline.Add(e);

                var byStart = new Dictionary<int, List<CellEdge>>();
                foreach (var e in outline)
                {
                    if (!byStart.TryGetValue(e.From, out var list)) byStart[e.From] = list = new List<CellEdge>();
                    list.Add(e);
                }

                // Encadeia as bordas em contornos fechados. HTML: qs, laço de k/P.
                var used = new HashSet<CellEdge>();
                var loops = new List<List<double2>>();
                foreach (var w in outline)
                {
                    if (used.Contains(w)) continue;
                    var loop = new List<double2>();
                    var cur = w;
                    while (cur != null && !used.Contains(cur))
                    {
                        used.Add(cur);
                        if (loop.Count > 0) loop.AddRange(cur.Points.Skip(1)); else loop.AddRange(cur.Points);
                        cur = byStart.TryGetValue(cur.To, out var next) ? next.FirstOrDefault(x => !used.Contains(x)) : null;
                    }
                    loops.Add(loop);
                }

                int tabs = 0, straight = 0;
                foreach (var w in outline)
                {
                    if (w.Points.Length <= 2) { straight++; continue; }
                    var mid = w.Points[w.Points.Length / 2];
                    int tc = (int)math.floor(mid.x / n), tr = (int)math.floor(mid.y / c);
                    if (!(tc >= 0 && tr >= 0 && tc < t && tr < r && inGroup.Contains(tr * t + tc))) tabs++;
                }

                var biggest = loops[0];
                foreach (var p in loops)
                    if (p.Count > 2 && Polygons.Area(p) > Polygons.Area(biggest)) biggest = p;

                var allInside = cells.All(w =>
                {
                    int row = w / t, col = w % t;
                    return Polygons.IsInside(new double2(col * n, row * c), planes) &&
                           Polygons.IsInside(new double2((col + 1) * n, row * c), planes) &&
                           Polygons.IsInside(new double2((col + 1) * n, (row + 1) * c), planes) &&
                           Polygons.IsInside(new double2(col * n, (row + 1) * c), planes);
                });
                var poly = allInside ? Polygons.Clean(biggest) : Polygons.Clip(biggest, sil, glass.SilhouetteSign);
                if (poly.Length < 3 || Polygons.Area(poly) < 1) continue;
                pieces.Add(new CutPiece(new[] { poly }, seed, tabs, straight));
            }

            if (figures != null)
                ClassicFigures.Apply(glass, size, pieces, new ClassicFigures.Grid
                {
                    Columns = t, Rows = r, CellWidth = n, CellHeight = c, CellSize = l, Seeds = seeds,
                    Horizontal = horiz, Vertical = vert, Planes = planes,
                }, figures);
            return new ClassicCutResult(t, r, pieces);
        }

        /// <summary>
        /// Escolhe colunas, linhas e o limiar de cobertura que chegam mais perto do tamanho pedido com células
        /// quase quadradas. HTML: Qa.
        /// </summary>
        internal static GridChoice ChooseGrid(StainedGlass glass, int size)
        {
            double t = glass.Width, r = glass.Height, s = glass.SilhouetteArea / (t * r);
            GridChoice best = null;
            var cands = new List<(int cols, int rows, double aspect, float[] fr)>();
            for (var n = 2; n <= 48; n++)
                for (var c = 2; c <= 48; c++)
                {
                    double l = t / n, d = r / c, m = l / d;
                    if (m < 0.7 || m > 1.43) continue;
                    var h = n * c * s;
                    if (h < size * 0.75 || h > size * 1.35) continue;
                    var g = Coverage(glass, n, c);
                    cands.Add((n, c, m, g));
                    foreach (var b in Thresholds)
                    {
                        var y = Count(g, b);
                        var x = math.abs(y - size) / (double)size * 100 + math.abs(math.log(m)) * 8 + math.abs(b - 0.25) * 6;
                        if (best == null || x < best.Score) best = new GridChoice(x, n, c, b, g, y);
                    }
                }
            if (best != null && best.Count != size)
                foreach (var (n, c, m, g) in cands)
                    for (var k = 10; k <= 50; k++)
                    {
                        var b = k / 100.0;
                        var y = Count(g, b);
                        if (y != size) continue;
                        var x = math.abs(math.log(m)) * 8 + math.abs(b - 0.25) * 6;
                        if (x < best.Score) best = new GridChoice(x, n, c, b, g, y);
                    }
            return best;
        }

        private static int Count(float[] g, double b)
        {
            var y = 0;
            foreach (var v in g) if (v >= b) y++;
            return y;
        }

        /// <summary>Fração de cada célula coberta pela silhueta, em float como o Float32Array. HTML: ks.</summary>
        private static float[] Coverage(StainedGlass glass, int a, int o)
        {
            var sil = glass.Silhouette;
            var planes = Polygons.EdgePlanes(sil, glass.SilhouetteSign);
            double n = glass.Width / a, c = glass.Height / o;
            double x0 = double.PositiveInfinity, y0 = double.PositiveInfinity, x1 = double.NegativeInfinity, y1 = double.NegativeInfinity;
            foreach (var p in sil)
            {
                if (p.x < x0) x0 = p.x;
                if (p.y < y0) y0 = p.y;
                if (p.x > x1) x1 = p.x;
                if (p.y > y1) y1 = p.y;
            }
            var d = new byte[(a + 1) * (o + 1)];
            for (var h = 0; h <= o; h++)
                for (var g = 0; g <= a; g++)
                    d[h * (a + 1) + g] = Polygons.IsInside(new double2(g * n, h * c), planes) ? (byte)1 : (byte)0;
            var m = new float[a * o];
            for (var h = 0; h < o; h++)
                for (var g = 0; g < a; g++)
                {
                    var b = h * (a + 1) + g;
                    if (d[b] + d[b + 1] + d[b + a + 1] + d[b + a + 2] == 4) { m[h * a + g] = 1; continue; }
                    double x = g * n, mm = h * c, v = x + n, vv = mm + c;
                    if (v < x0 || x > x1 || vv < y0 || mm > y1) continue;
                    var rect = new[] { new double2(x, mm), new double2(v, mm), new double2(v, vv), new double2(x, vv) };
                    var cut = Polygons.Clip(sil, rect, 1);
                    m[h * a + g] = cut.Length > 0 ? (float)(Polygons.Area(cut) / (n * c)) : 0f;
                }
            return m;
        }

        /// <summary>
        /// Célula-semente de cada célula: as cobertas acima do limiar são sementes; as parciais se juntam à
        /// vizinha mais cheia; as vazias ficam −1. HTML: js.
        /// </summary>
        private static int[] MergeCells(GridChoice grid)
        {
            int a = grid.Columns, o = grid.Rows;
            var r = grid.Coverage;
            var s = new int[a * o];
            for (var c = 0; c < a * o; c++)
                s[c] = r[c] >= grid.Threshold ? c : r[c] <= 1e-6 ? -1 : -2;

            var changed = true;
            var nb = new List<int>(4);
            while (changed)
            {
                changed = false;
                var pending = new List<int>();
                for (var l = 0; l < a * o; l++) if (s[l] == -2) pending.Add(l);
                // Ordena pela cobertura, da maior para a menor, estável como o sort do JS.
                pending = pending.OrderByDescending(l => r[l]).ToList();
                foreach (var l in pending)
                {
                    int row = l / a, col = l % a, d = -1;
                    double m = -1;
                    nb.Clear();
                    if (row > 0) nb.Add(l - a);
                    if (row < o - 1) nb.Add(l + a);
                    if (col > 0) nb.Add(l - 1);
                    if (col < a - 1) nb.Add(l + 1);
                    foreach (var h in nb)
                        if (s[h] >= 0 && r[h] > m) { m = r[h]; d = h; }
                    if (d >= 0) { s[l] = s[d]; changed = true; }
                }
            }
            for (var c = 0; c < a * o; c++)
            {
                if (s[c] != -2) continue;
                int row = c / a, col = c % a, best = -1;
                var bd = double.PositiveInfinity;
                for (var g = 0; g < a * o; g++)
                {
                    if (s[g] != g) continue;
                    double dr = g / a - row, dc = g % a - col, dist = dr * dr + dc * dc;
                    if (dist < bd) { bd = dist; best = g; }
                }
                s[c] = best;
            }
            return s;
        }

        /// <summary>
        /// Uma borda com aba de <paramref name="a"/> a <paramref name="b"/>, para o lado <paramref name="side"/>,
        /// com o tamanho da célula <paramref name="cell"/>. HTML: Ps(e, a, o, t, r).
        /// </summary>
        private static double2[] Tab(double2 a, double2 b, int side, double cell, CutRandom rnd)
        {
            double s = a.x, i = a.y, n = b.x, c = b.y;
            var l = Polygons.Hypot(n - s, c - i);
            double d = (n - s) / l, m = (c - i) / l, h = -m * side, g = d * side;
            var bb = 0.5 + rnd.Between(-0.06, 0.06);
            var y = cell * rnd.Between(0.92, 1.08);
            var x = bb * l;
            double2 P(double z, double cc) => new double2(s + d * z + h * cc, i + m * z + g * cc);
            var v = new List<double2>(31)
            {
                P(0, 0), P(x - 0.17 * y, 0), P(x - 0.11 * y, 0.03 * y), P(x - 0.09 * y, 0.075 * y),
            };
            double rad = 0.12 * y, cy = 0.18 * y;
            for (var z = 0; z < 23; z++)
            {
                var ang = (222 - z * 12) * math.PI_DBL / 180;
                v.Add(P(x + rad * math.cos(ang), cy + rad * math.sin(ang)));
            }
            v.Add(P(x + 0.09 * y, 0.075 * y));
            v.Add(P(x + 0.11 * y, 0.03 * y));
            v.Add(P(x + 0.17 * y, 0));
            v.Add(P(l, 0));
            return v.ToArray();
        }

        private static double2[] Reversed(double2[] p)
        {
            var q = (double2[])p.Clone();
            System.Array.Reverse(q);
            return q;
        }

        /// <summary>Uma borda de célula: pontos, canto de saída, canto de chegada e célula vizinha (−1 fora).</summary>
        private sealed class CellEdge
        {
            public CellEdge(double2[] points, int from, int to, int neighbor)
            {
                Points = points;
                From = from;
                To = to;
                Neighbor = neighbor;
            }

            public double2[] Points { get; }
            public int From { get; }
            public int To { get; }
            public int Neighbor { get; }
        }

        /// <summary>A grade escolhida por <see cref="ChooseGrid"/> (HTML: retorno de Qa).</summary>
        internal sealed class GridChoice
        {
            public GridChoice(double score, int columns, int rows, double threshold, float[] coverage, int count)
            {
                Score = score;
                Columns = columns;
                Rows = rows;
                Threshold = threshold;
                Coverage = coverage;
                Count = count;
            }

            public double Score { get; }
            public int Columns { get; }
            public int Rows { get; }
            public double Threshold { get; }
            public float[] Coverage { get; }
            public int Count { get; }
        }
    }
}
