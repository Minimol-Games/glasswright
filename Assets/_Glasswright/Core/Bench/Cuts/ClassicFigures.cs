using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// D12 · peças figurativas do clássico (opção mesa.figuras ligada): num bloco de 2×2 células inteiras, a figura
    /// fica no vértice do meio e as 4 peças do bloco viram 3 peças em volta dela mais a própria figura.
    /// HTML: bancada ftq_figurasAplicar e ftq_figBloco.
    /// </summary>
    internal static class ClassicFigures
    {
        /// <summary>Figuras simétricas, que nunca são espelhadas. HTML: ftq_figBloco.</summary>
        private static readonly HashSet<string> Symmetric = new HashSet<string>
            { "caco", "coracao", "estrela", "sol", "trevo", "coruja", "gato", "sino", "leque", "borboleta", "xicara" };

        /// <summary>Raios (índices das 8 bordas do contorno do bloco) que dividem o bloco em 3 peças. HTML: lay.</summary>
        private static readonly int[][] Layouts =
        {
            new[] { 1, 4, 6 }, new[] { 3, 6, 0 }, new[] { 5, 0, 2 }, new[] { 7, 2, 4 },
            new[] { 1, 3, 7 }, new[] { 3, 5, 1 }, new[] { 5, 7, 3 }, new[] { 7, 1, 5 },
        };

        private static readonly double[] Scales = { 0.64, 0.58, 0.52 };

        /// <summary>Quantas figuras cabem num corte do tamanho dado. HTML: ftq_figQtd.</summary>
        public static int Quantity(int size) => size <= 60 ? 1 : size <= 200 ? 2 : 3;

        /// <summary>A grade do clássico já cortada, com as bordas e as sementes. HTML: o G passado às figuras.</summary>
        internal sealed class Grid
        {
            public int Columns, Rows;
            public double CellWidth, CellHeight, CellSize;
            public int[] Seeds;
            public double2[][][] Horizontal, Vertical;
            public double[] Planes;
        }

        /// <summary>Troca as peças dos blocos escolhidos pelas peças figurativas, no lugar. HTML: ftq_figurasAplicar.</summary>
        public static void Apply(StainedGlass glass, int size, List<CutPiece> pieces, Grid g, FigureSet figures)
        {
            int t = g.Columns, r = g.Rows;
            double n = g.CellWidth, c = g.CellHeight;
            if (t < 4 || r < 4) return;
            var list = figures.ForWindow(glass.Id);
            var qty = math.min(list.Count, Quantity(size));

            var byCell = new Dictionary<int, int>();
            for (var i = 0; i < pieces.Count; i++) byCell[pieces[i].Cell.Value] = i;
            var count = new Dictionary<int, int>();
            for (var i = 0; i < t * r; i++)
                if (g.Seeds[i] >= 0) count[g.Seeds[i]] = count.TryGetValue(g.Seeds[i], out var k0) ? k0 + 1 : 1;

            var corners = new sbyte[(t + 1) * (r + 1)];
            for (var i = 0; i < corners.Length; i++) corners[i] = -1;
            bool Corner(int z, int col)
            {
                var i = z * (t + 1) + col;
                if (corners[i] < 0) corners[i] = Polygons.IsInside(new double2(col * n, z * c), g.Planes) ? (sbyte)1 : (sbyte)0;
                return corners[i] == 1;
            }
            var memo = new sbyte[t * r];
            for (var i = 0; i < memo.Length; i++) memo[i] = -1;
            bool Inside(int z, int col)
            {
                if (z < 0 || col < 0 || z >= r || col >= t || g.Seeds[z * t + col] < 0) return false;
                var i = z * t + col;
                if (memo[i] < 0)
                    memo[i] = Corner(z, col) && Corner(z, col + 1) && Corner(z + 1, col) && Corner(z + 1, col + 1) ? (sbyte)1 : (sbyte)0;
                return memo[i] == 1;
            }
            bool Whole(int z, int col)
            {
                var i = z * t + col;
                return Inside(z, col) && g.Seeds[i] == i && count.TryGetValue(i, out var k) && k == 1 && byCell.ContainsKey(i);
            }

            var cand = new List<int2>();
            for (var z = 1; z <= r - 3; z++)
                for (var col = 1; col <= t - 3; col++)
                {
                    if (!(Whole(z, col) && Whole(z, col + 1) && Whole(z + 1, col) && Whole(z + 1, col + 1))) continue;
                    var ok = true;
                    for (var dz = -1; dz <= 2 && ok; dz++)
                        for (var dc = -1; dc <= 2; dc++)
                            if (!Inside(z + dz, col + dc)) { ok = false; break; }
                    if (ok) cand.Add(new int2(z, col));
                }
            if (cand.Count == 0) return;

            // HTML: C2(Q1(e.id + "|fig") ^ a·131).
            var rnd = new CutRandom(unchecked(CutHash.Fnv1a(glass.Id + "|fig") ^ (uint)(size * 131)));
            var chosen = new List<(int2 Block, Block Result, string Name)>();
            double cx = glass.Width / 2, cy = glass.Height / 2;
            bool Far(int2 a, int2 b) => math.max(math.abs(a.x - b.x), math.abs(a.y - b.y)) >= 3;
            double ToCenter(int2 q) => Polygons.Hypot((q.y + 1) * n - cx, (q.x + 1) * c - cy);

            for (var k = 0; k < qty; k++)
            {
                var free = cand.Where(q => chosen.All(o => Far(q, o.Block))).ToList();
                if (free.Count == 0) break;
                int2 b;
                if (list[k] == "caco")
                {
                    b = free[0];
                    for (var j = 1; j < free.Count; j++) b = ToCenter(b) <= ToCenter(free[j]) ? b : free[j];
                }
                else if (chosen.Count == 0)
                {
                    var mid = free.Where(q => math.abs((q.y + 1) * n - cx) < glass.Width * 0.3 &&
                                              math.abs((q.x + 1) * c - cy) < glass.Height * 0.3).ToList();
                    var from = mid.Count > 0 ? mid : free;
                    b = from[(int)math.floor(rnd.Next() * from.Count)];
                }
                else
                {
                    var best = -1.0;
                    b = free[0];
                    foreach (var q in free)
                    {
                        var d = chosen.Min(o => Polygons.Hypot(q.x - o.Block.x, q.y - o.Block.y)) + rnd.Next() * 0.8;
                        if (d > best) { best = d; b = q; }
                    }
                }

                var res = BuildBlock(g, b.x, b.y, figures.Shape(list[k]), list[k], rnd);
                if (res == null)
                {
                    cand.Remove(b);
                    k--;
                    if (cand.Count == 0) break;
                    continue;
                }
                chosen.Add((b, res, list[k]));
            }

            foreach (var (b, res, name) in chosen)
            {
                int z = b.x, col = b.y;
                var idx = new[] { z * t + col, z * t + col + 1, (z + 1) * t + col, (z + 1) * t + col + 1 }
                    .Select(q => byCell[q]).OrderBy(q => q).ToArray();
                var polys = res.Pieces.Select(p => Polygons.Clean(p.Poly)).Append(Polygons.Clean(res.Figure)).ToArray();
                if (polys.Any(p => p.Length < 3)) continue;
                for (var w = 0; w < 4; w++)
                {
                    var cell = pieces[idx[w]].Cell;
                    pieces[idx[w]] = w < 3
                        ? new CutPiece(new[] { polys[w] }, cell, res.Pieces[w].Tabs, res.Pieces[w].Straight)
                        : new CutPiece(new[] { polys[w] }, cell, null, 0, name);
                }
            }
        }

        private sealed class Block
        {
            public List<(List<double2> Poly, int Tabs, int Straight)> Pieces;
            public List<double2> Figure;
        }

        /// <summary>
        /// A figura no vértice do meio do bloco (linha <paramref name="z0"/>, coluna <paramref name="c0"/>) e as 3
        /// peças em volta, separadas por raios do vértice até 3 cantos do contorno. Null se não couber. HTML: ftq_figBloco.
        /// </summary>
        private static Block BuildBlock(Grid g, int z0, int c0, double2[] shape, string name, CutRandom rnd)
        {
            double n = g.CellWidth, c = g.CellHeight, l = g.CellSize;
            var x = g.Horizontal;
            var m = g.Vertical;
            var v = new double2((c0 + 1) * n, (z0 + 1) * c);
            var ring = new[]
            {
                x[z0 - 1][c0], x[z0 - 1][c0 + 1], m[z0][c0 + 1], m[z0 + 1][c0 + 1],
                Reversed(x[z0 + 1][c0 + 1]), Reversed(x[z0 + 1][c0]), Reversed(m[z0 + 1][c0 - 1]), Reversed(m[z0][c0 - 1]),
            };
            var lp = new List<double2>();
            var esp = new int[8];
            for (var e = 0; e < 8; e++)
            {
                esp[e] = lp.Count > 0 ? lp.Count - 1 : 0;
                lp.AddRange(lp.Count > 0 ? ring[e].Skip(1) : ring[e]);
            }
            lp.RemoveAt(lp.Count - 1);
            var nn = lp.Count;
            if (shape == null) return null;

            var mirror = !Symmetric.Contains(name) && rnd.Next() < 0.5;
            var fig0 = mirror ? shape.Select(q => new double2(-q.x, q.y)).Reverse().ToArray() : shape;

            var first = Layouts.Take(4).ToList();
            var last = Layouts.Skip(4).ToList();
            // HTML: lay.slice(0,4).sort(() => rnd() - .5) e lay.slice(4).sort(...), com o sort frio do Chrome.
            V8Sort.Sort(first, (_, __) => rnd.Next() - 0.5);
            V8Sort.Sort(last, (_, __) => rnd.Next() - 0.5);
            var order = first.Concat(last).ToList();

            foreach (var esc in Scales)
            {
                var s = esc * math.min(n, c);
                var f = fig0.Select(q => new double2(v.x + q.x * s, v.y + q.y * s)).ToArray();
                var nf = f.Length;
                double fx0 = double.PositiveInfinity, fy0 = double.PositiveInfinity, fx1 = double.NegativeInfinity, fy1 = double.NegativeInfinity;
                var mg = 0.05 * l;
                foreach (var q in f)
                {
                    fx0 = math.min(fx0, q.x); fy0 = math.min(fy0, q.y);
                    fx1 = math.max(fx1, q.x); fy1 = math.max(fy1, q.y);
                }
                var near = new List<int>();
                for (var j = 0; j < nn; j++)
                {
                    var a = lp[j];
                    var bb = lp[(j + 1) % nn];
                    if (math.max(a.x, bb.x) < fx0 - mg || math.min(a.x, bb.x) > fx1 + mg ||
                        math.max(a.y, bb.y) < fy0 - mg || math.min(a.y, bb.y) > fy1 + mg) continue;
                    near.Add(j);
                }
                var fits = true;
                for (var i = 0; i < nf && fits; i++)
                    foreach (var j in near)
                        if (DistanceToSegment(f[i], lp[j], lp[(j + 1) % nn]) < mg) { fits = false; break; }
                if (!fits) continue;

                foreach (var rays in order)
                {
                    var cuts = new List<(int K, int J, double2 P, int I)>();
                    var good = true;
                    foreach (var k in rays)
                    {
                        var q = lp[esp[k]];
                        var hits = 0;
                        int hj = 0;
                        double ht = 0;
                        for (var j = 0; j < nf; j++)
                        {
                            if (!SegmentHit(v, q, f[j], f[(j + 1) % nf], out var tt)) continue;
                            if (hits == 0) { hj = j; ht = tt; }
                            hits++;
                        }
                        if (hits != 1) { good = false; break; }
                        var p = new double2(v.x + (q.x - v.x) * ht, v.y + (q.y - v.y) * ht);
                        for (var j = 0; j < nn && good; j++)
                        {
                            if (j == esp[k] || (j + 1) % nn == esp[k]) continue;
                            if (SegmentHit(p, q, lp[j], lp[(j + 1) % nn], out _)) good = false;
                        }
                        if (!good) break;
                        cuts.Add((k, hj, p, esp[k]));
                    }
                    if (!good) continue;
                    cuts.Sort((a, bb) => a.K.CompareTo(bb.K));

                    var block = new Block { Pieces = new List<(List<double2>, int, int)>(), Figure = new List<double2>() };
                    for (var w = 0; w < 3; w++)
                    {
                        var a = cuts[w];
                        var bb = cuts[(w + 1) % 3];
                        var poly = new List<double2>();
                        int tabs = 0, straight = 0;
                        for (var i = a.I; ; i = (i + 1) % nn)
                        {
                            poly.Add(lp[i]);
                            if (i == bb.I) break;
                        }
                        for (var e = a.K; e != bb.K; e = (e + 1) % 8)
                            if (ring[e].Length > 2) tabs++; else straight++;
                        poly.Add(bb.P);
                        for (var j = bb.J; j != a.J; j = (j - 1 + nf) % nf) poly.Add(f[j]);
                        poly.Add(a.P);
                        block.Pieces.Add((poly, tabs, straight));
                    }
                    for (var j = 0; j < nf; j++)
                    {
                        block.Figure.Add(f[j]);
                        foreach (var q in cuts)
                            if (q.J == j) block.Figure.Add(q.P);
                    }
                    return block;
                }
            }
            return null;
        }

        /// <summary>Interseção do segmento PQ com AB: t ao longo de PQ em [0, 1], s ao longo de AB em [0, 1). HTML: ftq_segX.</summary>
        private static bool SegmentHit(double2 p, double2 q, double2 a, double2 b, out double t)
        {
            t = 0;
            double dx = q.x - p.x, dy = q.y - p.y, ex = b.x - a.x, ey = b.y - a.y, den = dx * ey - dy * ex;
            if (math.abs(den) < 1e-12) return false;
            double wx = a.x - p.x, wy = a.y - p.y;
            t = (wx * ey - wy * ex) / den;
            var s = (wx * dy - wy * dx) / den;
            return t >= 0 && t <= 1 && s >= 0 && s < 1;
        }

        /// <summary>Distância do ponto ao segmento AB. HTML: ftq_distSeg.</summary>
        private static double DistanceToSegment(double2 p, double2 a, double2 b)
        {
            double ex = b.x - a.x, ey = b.y - a.y, l2 = ex * ex + ey * ey;
            var t = l2 != 0 ? math.max(0, math.min(1, ((p.x - a.x) * ex + (p.y - a.y) * ey) / l2)) : 0;
            return Polygons.Hypot(p.x - a.x - t * ex, p.y - a.y - t * ey);
        }

        private static double2[] Reversed(double2[] p)
        {
            var q = (double2[])p.Clone();
            System.Array.Reverse(q);
            return q;
        }
    }
}
