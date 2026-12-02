using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// D12 · corte radial: um miolo e anéis de setores numa elipse ajustada à silhueta, recortados por ela. Setores
    /// pequenos demais se juntam ao vizinho; o número de peças é corrigido em até 3 tentativas.
    /// HTML: bancada Ha (com ja e Os).
    /// </summary>
    public static class RadialCut
    {
        public static RadialCutResult Generate(StainedGlass glass, int size)
        {
            // HTML: Ha.
            double o = size;
            var t = Rings(glass, o);
            for (var i = 0; i < 3; i++)
            {
                var n = t.Pieces.Count;
                if (math.abs(n - size) / (double)size <= 0.06) break;
                o = math.max(8, math.floor(o * size / n + 0.5));
                t = Rings(glass, o);
            }

            // Renumera os anéis pulando os que ficaram vazios.
            var rings = new List<int>();
            var map = new Dictionary<int, int>();
            for (var n = 0; n < t.Counts.Count; n++)
            {
                if (t.Counts[n] <= 0) continue;
                map[n] = rings.Count;
                rings.Add(t.Counts[n]);
            }
            var pieces = t.Pieces.Select(p => new CutPiece(new[] { p.Points }, ring: map[p.Ring])).ToList();
            return new RadialCutResult(t.Center, t.SemiAxes, t.Radii, rings, t.Half, pieces);
        }

        /// <summary>
        /// Peças de cada anel, do miolo para fora, para um alvo de <paramref name="e"/> peças: escolhe o número de
        /// anéis cujos setores ficam mais perto de quadrados. HTML: Os(e, meio).
        /// </summary>
        internal static int[] RingCounts(double e, bool half)
        {
            var o = half ? math.PI_DBL : 2 * math.PI_DBL;
            int bestR = 0;
            double bestC = 0, bestScore = 0;
            for (var s = 2; s <= 16; s++)
            {
                var i = (e - 1) / (s * (s + 1) / 2);
                var n = math.abs(math.log(i / o));
                if (bestR == 0 || n < bestScore) { bestR = s; bestC = i; bestScore = n; }
            }
            var r = new int[bestR + 1];
            r[0] = 1;
            for (var s = 1; s <= bestR; s++) r[s] = (int)math.max(half ? 2 : 3, math.floor(bestC * s + 0.5));
            return r;
        }

        private sealed class Sector
        {
            public double A0, A1, Area;
            public double2[] Points;
        }

        private sealed class RingsResult
        {
            public double2 Center, SemiAxes;
            public bool Half;
            public List<double> Radii;
            public List<int> Counts;
            public List<(double2[] Points, int Ring)> Pieces;
        }

        /// <summary>Um corte radial para o alvo <paramref name="a"/>, sem a correção do número de peças. HTML: ja.</summary>
        private static RingsResult Rings(StainedGlass glass, double a)
        {
            var sil = glass.Silhouette;
            var sgn = glass.SilhouetteSign;
            var planes = Polygons.EdgePlanes(sil, sgn);
            var half = glass.Shape == "meia_lua" || glass.Shape == "arco_abatido";
            double x0 = double.PositiveInfinity, y0 = double.PositiveInfinity, x1 = double.NegativeInfinity, y1 = double.NegativeInfinity;
            foreach (var p in sil)
            {
                if (p.x < x0) x0 = p.x;
                if (p.y < y0) y0 = p.y;
                if (p.x > x1) x1 = p.x;
                if (p.y > y1) y1 = p.y;
            }
            double cx = (x0 + x1) / 2, cy, ax, ay;
            if (half) { cy = y1; ax = (x1 - x0) / 2; ay = y1 - y0; }
            else { cy = Polygons.Centroid(sil).y; ax = (x1 - x0) / 2; ay = (y1 - y0) / 2; }

            var d = sil.Select(p => new double2((p.x - cx) / ax, (p.y - cy) / ay)).ToArray();
            var outer = d.Max(p => Polygons.Hypot(p.x, p.y)) + 0.02;
            var h = math.sqrt((half ? 2 : 1) * Polygons.Area(d) / math.PI_DBL);
            var g = RingCounts(a, half);
            double total = g.Sum(), acc = 0;
            var radii = new List<double>(g.Length);
            for (var b = 0; b < g.Length; b++)
            {
                acc += g[b];
                radii.Add(b < g.Length - 1 ? h * math.sqrt(acc / total) : outer);
            }
            double start = half ? 180 : -90, span = half ? 180 : 360;

            double2 At(double w, double deg)
            {
                var k = deg * math.PI_DBL / 180;
                return new double2(cx + ax * w * math.cos(k), cy + ay * w * math.sin(k));
            }
            // Setor do raio w ao raio rr, do ângulo k ao p (graus), recortado pela silhueta.
            double2[] Wedge(double w, double rr, double k, double p)
            {
                var steps = (int)math.max(2, math.ceil((p - k) / 3));
                var q = new List<double2>(2 * steps + 2);
                for (var i = 0; i <= steps; i++) q.Add(At(rr, k + (p - k) * i / steps));
                if (w <= 1e-6) q.Add(new double2(cx, cy));
                else for (var i = steps; i >= 0; i--) q.Add(At(w, k + (p - k) * i / steps));
                return Polygons.Clip(q, sil, sgn);
            }
            // Quantos de 5 pontos da borda radial no ângulo k caem dentro da silhueta.
            int InsideAlong(double w, double rr, double k)
            {
                var c = 0;
                for (var i = 1; i <= 5; i++)
                    if (Polygons.IsInside(At(w + (rr - w) * i / 6, k), planes)) c++;
                return c;
            }

            var pieces = new List<(double2[], int)>();
            var counts = new List<int>();
            for (var b = 0; b < g.Length; b++)
            {
                var w = g[b];
                double k = b == 0 ? 0 : radii[b - 1], p = radii[b];
                if (w == 1)
                {
                    double2[] core;
                    if (half) core = Wedge(0, p, 180, 360);
                    else
                    {
                        var circle = new double2[72];
                        for (var c2 = 0; c2 < 72; c2++) circle[c2] = At(p, c2 * 5);
                        core = Polygons.Clip(circle, sil, sgn);
                    }
                    if (core.Length > 0) { pieces.Add((core, b)); counts.Add(1); }
                    else counts.Add(0);
                    continue;
                }

                var first = start + (!half && b % 2 == 1 ? 0.5 * span / w : 0);
                var q = new List<Sector>(w);
                for (var kk = 0; kk < w; kk++)
                {
                    var a0 = first + kk * span / w;
                    var a1 = a0 + span / w;
                    var pts = Wedge(k, p, a0, a1);
                    q.Add(new Sector { A0 = a0, A1 = a1, Points = pts, Area = pts.Length > 0 ? Polygons.Area(pts) : 0 });
                }
                q = q.Where(s => s.Area > 0.5).ToList();
                var mean = q.Sum(s => s.Area) / math.max(1, q.Count);

                // Junta cada setor pequeno (< 30% da média) ao vizinho contíguo com mais borda dentro da silhueta.
                var changed = true;
                while (changed && q.Count > 1)
                {
                    changed = false;
                    for (var kk = 0; kk < q.Count; kk++)
                    {
                        var s = q[kk];
                        if (s.Area >= 0.3 * mean) continue;
                        var prev = q[(kk - 1 + q.Count) % q.Count];
                        var next = q[(kk + 1) % q.Count];
                        bool Touch(Sector x, Sector y) => math.abs(((x.A1 - y.A0) % 360 + 360) % 360) < 1e-6;
                        var options = new List<(Sector Q, bool Before, int F)>(2);
                        if ((kk > 0 || !half) && Touch(prev, s)) options.Add((prev, true, InsideAlong(k, p, s.A0)));
                        if ((kk < q.Count - 1 || !half) && Touch(s, next)) options.Add((next, false, InsideAlong(k, p, s.A1)));
                        var valid = options.Where(x => x.F > 0 && x.Q != s).ToList();
                        if (valid.Count == 0) continue;
                        // HTML: sort((a, b) => b.f - a.f || b.q.area - a.q.area); com 2 itens, troca só se o 2º vence.
                        var pick = valid[0];
                        if (valid.Count == 2 && (valid[1].F - valid[0].F > 0 ||
                                                 (valid[1].F == valid[0].F && valid[1].Q.Area - valid[0].Q.Area > 0)))
                            pick = valid[1];
                        var r2 = pick.Q;
                        if (pick.Before) r2.A1 += s.A1 - s.A0;
                        else r2.A0 -= s.A1 - s.A0;
                        r2.Points = Wedge(k, p, r2.A0, r2.A1);
                        r2.Area = r2.Points.Length > 0 ? Polygons.Area(r2.Points) : 0;
                        q.RemoveAt(kk);
                        changed = true;
                        break;
                    }
                }
                foreach (var s in q) pieces.Add((s.Points, b));
                counts.Add(q.Count);
            }

            return new RingsResult
            {
                Center = new double2(Polygons.Round1(cx), Polygons.Round1(cy)),
                SemiAxes = new double2(Polygons.Round1(ax), Polygons.Round1(ay)),
                Half = half,
                Radii = radii.Select(r => math.floor(r * 1e3 + 0.5) / 1e3).ToList(),
                Counts = counts,
                Pieces = pieces,
            };
        }
    }
}
