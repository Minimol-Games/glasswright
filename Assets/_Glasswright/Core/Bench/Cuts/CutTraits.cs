using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// D12 · os dados de cada peça além da geometria (<see cref="PieceTraits"/>). Nos cortes de chumbo e estrutura
    /// as peças são regiões inteiras do desenho, então tudo sai da geometria das regiões (HTML: Ws). No clássico e no
    /// radial as peças cortam as regiões, e o HTML rasteriza o desenho num canvas de 380 px para medir
    /// (HTML: qa); o porte rasteriza por conta própria (<see cref="CutRaster"/>). Nos dois casos a área e a forma
    /// vêm depois (HTML: _7). HTML: bancada B6.
    /// </summary>
    public static class CutTraits
    {
        /// <summary>Tags de região que contam como detalhe (olho, bico…). HTML: Hs.</summary>
        private static readonly HashSet<string> DetailTags = new HashSet<string>
        {
            "bico", "pupila", "olho", "olho_pena", "olho_joia", "crista", "cabeca", "orelha", "pe", "asa_lib",
            "cereja", "relogio", "lanterna", "joia_centro", "aureola",
        };

        /// <summary>Lado do canvas do HTML, em px, no maior eixo do desenho. HTML: qa, 380.</summary>
        private const double RasterSize = 380;

        /// <summary>Região de detalhe: tag de detalhe ou vidro pintado. HTML: Za.</summary>
        internal static bool IsDetail(StainedGlassRegion region) =>
            (region.Tag != null && DetailTags.Contains(region.Tag)) || region.Glass == "pintado";

        /// <summary>Dados das peças feitas de regiões inteiras (cortes de chumbo e estrutura). HTML: Ws + _7.</summary>
        public static IReadOnlyList<PieceTraits> FromRegions(StainedGlass glass, IReadOnlyList<CutPiece> pieces)
        {
            var regions = glass.Regions;
            var adjacency = LeadCut.Adjacency(glass);
            var sil = glass.Silhouette;
            var owner = new Dictionary<int, int>();
            for (var l = 0; l < pieces.Count; l++)
                foreach (var d in pieces[l].Regions) owner[d] = l;

            var n = pieces.Count;
            var family = new ColorFamily[n];
            var border = new bool[n];
            var detail = new bool[n];
            var shares = new IReadOnlyList<(int, double)>[n];
            var centers = new double2[n];
            var neighbors = new IReadOnlyList<int>[n];
            var lead = new double[n];
            for (var l = 0; l < n; l++)
            {
                var c = pieces[l];
                var famArea = new List<(ColorFamily Family, double Area)>();
                double m = 0, h = 0, g = 0, b = 0;
                var regionArea = new List<(int, double)>();
                foreach (var r in c.Regions)
                {
                    var pts = regions[r].Points;
                    var v = Polygons.Area(pts);
                    var f = ColorFamilies.Of(regions[r].Color);
                    var k = famArea.FindIndex(e => e.Family == f);
                    if (k < 0) famArea.Add((f, v));
                    else famArea[k] = (f, famArea[k].Area + v);
                    var cc = Polygons.Centroid(pts);
                    h += cc.x * v;
                    g += cc.y * v;
                    m += v;
                    regionArea.Add((r, v));
                }
                family[l] = Dominant(famArea);
                shares[l] = Shares(regionArea);
                h /= m;
                g /= m;
                if (!c.Polygons.Any(p => Polygons.Contains(p, h, g)))
                {
                    var p = InteriorPoint(Largest(c.Polygons));
                    h = p.x;
                    g = p.y;
                }
                centers[l] = new double2(Polygons.Round1(h), Polygons.Round1(g));

                var y = 0.0;
                foreach (var poly in c.Polygons)
                    for (var vi = 0; vi < poly.Length; vi++)
                    {
                        var v = poly[vi];
                        var s = poly[(vi + 1) % poly.Length];
                        var len = Polygons.Hypot(s.x - v.x, s.y - v.y);
                        b += len;
                        double z = (v.x + s.x) / 2, cy = (v.y + s.y) / 2, e = double.PositiveInfinity;
                        for (var w = 0; w < sil.Length && e > 1.5; w++)
                        {
                            var bb = sil[w];
                            var kk = sil[(w + 1) % sil.Length];
                            e = math.min(e, Polygons.DistanceToSegment(z, cy, bb.x, bb.y, kk.x, kk.y));
                        }
                        if (e <= 1.5) y += len;
                    }
                border[l] = y > 8;
                detail[l] = c.Regions.Any(r => IsDetail(regions[r])) ||
                    glass.Paint.Any(stroke => stroke.Points.Any(pt => c.Polygons.Any(p => Polygons.Contains(p, pt.x, pt.y))));
                lead[l] = b / math.sqrt(m);

                var near = new SortedSet<int>();
                foreach (var (i, j, _) in adjacency)
                {
                    if (c.Regions.Contains(i) && owner.TryGetValue(j, out var oj) && oj != l) near.Add(oj);
                    if (c.Regions.Contains(j) && owner.TryGetValue(i, out var oi) && oi != l) near.Add(oi);
                }
                neighbors[l] = near.ToList();
            }

            var cut = Percentile60(lead);
            var heavy = lead.Select(x => x >= cut).ToArray();
            return WithShape(pieces, family, border, detail, shares, centers, neighbors, heavy);
        }

        /// <summary>
        /// Dados das peças que cortam as regiões (clássico e radial), medidos numa rasterização do desenho com 380 px
        /// no maior eixo. HTML: qa + _7.
        /// </summary>
        public static IReadOnlyList<PieceTraits> FromRaster(StainedGlass glass, IReadOnlyList<CutPiece> pieces)
        {
            var o = RasterSize / math.max(glass.Width, glass.Height);
            var t = (int)math.ceil(glass.Width * o) + 4;
            var r = (int)math.ceil(glass.Height * o) + 4;
            var raster = new CutRaster(t, r, o);

            var regionLabel = raster.Labels(glass.Regions.Select(e => (IReadOnlyList<double2[]>)new[] { e.Points }));
            var pieceLabel = raster.Labels(pieces.Select(e => e.Polygons));
            var inside = raster.Alpha(new[] { glass.Silhouette }, null);
            var detailFills = glass.Regions.Where(IsDetail).Select(e => e.Points).ToList();
            var detailMask = raster.Alpha(detailFills, glass.Paint);

            var regionFamily = glass.Regions.Select(e => ColorFamilies.Of(e.Color)).ToArray();
            var n = pieces.Count;
            var stats = new Stats[n];
            for (var k = 0; k < n; k++) stats[k] = new Stats();
            for (var e = 0; e < r; e++)
                for (var w = 0; w < t; w++)
                {
                    var b = pieceLabel[e * t + w];
                    if (b < 1) continue;
                    var k = stats[b - 1];
                    k.N++;
                    k.Sx += w;
                    k.Sy += e;
                    if (detailMask[e * t + w] > 100) k.Det++;
                    var p = regionLabel[e * t + w];
                    if (p > 0)
                    {
                        k.Fam[(int)regionFamily[p - 1]]++;
                        k.Reg.Add(p - 1);
                    }
                    else k.Lead++;
                    for (var d = 0; d < 4; d++)
                    {
                        int dx = Offsets[d, 0], dy = Offsets[d, 1], q = w + dx, gg = e + dy;
                        if (q < 0 || gg < 0 || q >= t || gg >= r) { k.Border++; continue; }
                        if (inside[gg * t + q] < 128) { k.Border++; continue; }
                        var kk = pieceLabel[gg * t + q];
                        if (kk > 0 && kk != b && dx >= 0 && dy >= 0) k.Viz.Add(kk - 1);
                    }
                }

            var total = new double[6];
            foreach (var s in stats)
                for (var f = 0; f < 6; f++) total[f] += s.Fam[f];
            var z = total.Sum();
            if (z == 0) z = 1;

            var family = new ColorFamily[n];
            var border = new bool[n];
            var detail = new bool[n];
            var shares = new IReadOnlyList<(int, double)>[n];
            var centers = new double2[n];
            var lead = new double[n];
            for (var w = 0; w < n; w++)
            {
                var bs = stats[w];
                var kSum = bs.Fam.Sum();
                if (kSum == 0) kSum = 1;
                int best = 5;
                double score = -1;
                for (var f = 0; f < 6; f++)
                {
                    var c2 = bs.Fam[f] / kSum;
                    if (c2 < .15) continue;
                    var sc = c2 / math.sqrt(math.max(.02, total[f] / z));
                    if (sc > score) { score = sc; best = f; }
                }
                family[w] = score > 0 ? (ColorFamily)best : ColorFamily.Neutrals;
                border[w] = bs.Border >= 8 * o;
                detail[w] = bs.Det > math.max(10, bs.N * .05);
                shares[w] = Shares(bs.Reg.Entries);
                lead[w] = bs.Lead / math.max(1, math.sqrt(bs.N));

                double qx = 0, qy = 0, ga = 0;
                foreach (var poly in pieces[w].Polygons)
                {
                    var wa = Polygons.Area(poly);
                    var cc = Polygons.Centroid(poly);
                    qx += cc.x * wa;
                    qy += cc.y * wa;
                    ga += wa;
                }
                qx /= ga != 0 ? ga : 1;
                qy /= ga != 0 ? ga : 1;
                if (!pieces[w].Polygons.Any(p => Polygons.Contains(p, qx, qy)) && bs.N > 0)
                {
                    double kx = (double)bs.Sx / bs.N, ky = (double)bs.Sy / bs.N, best2 = double.PositiveInfinity;
                    int px = 0, py = 0;
                    for (var s2 = 0; s2 < r; s2++)
                        for (var hh = 0; hh < t; hh++)
                            if (pieceLabel[s2 * t + hh] == w + 1)
                            {
                                var r2 = (hh - kx) * (hh - kx) + (s2 - ky) * (s2 - ky);
                                if (r2 < best2) { best2 = r2; px = hh; py = s2; }
                            }
                    qx = (px - 2 + .5) / o;
                    qy = (py - 2 + .5) / o;
                }
                centers[w] = new double2(Polygons.Round1(qx), Polygons.Round1(qy));
            }

            var near = new SortedSet<int>[n];
            for (var w = 0; w < n; w++) near[w] = new SortedSet<int>();
            for (var w = 0; w < n; w++)
                foreach (var (b, count) in stats[w].Viz.Entries)
                    if (count >= 2)
                    {
                        near[w].Add(b);
                        near[b].Add(w);
                    }

            var cut = Percentile60(lead);
            var heavy = lead.Select(x => x >= cut && x > 0).ToArray();
            return WithShape(pieces, family, border, detail, shares, centers,
                near.Select(s => (IReadOnlyList<int>)s.ToList()).ToArray(), heavy);
        }

        /// <summary>Vizinhança a 2 px nas 4 direções; só as duas primeiras contam vizinhas. HTML: qa.</summary>
        private static readonly int[,] Offsets = { { 2, 0 }, { 0, 2 }, { -2, 0 }, { 0, -2 } };

        /// <summary>Contagens de uma peça na rasterização. HTML: qa, M[i].</summary>
        private sealed class Stats
        {
            public int N, Lead, Border, Det;
            public long Sx, Sy;
            public readonly double[] Fam = new double[6];
            public readonly OrderedCounter Reg = new OrderedCounter();
            public readonly OrderedCounter Viz = new OrderedCounter();
        }

        /// <summary>Contador que lembra a ordem da primeira vez de cada chave, como o Map do JS.</summary>
        private sealed class OrderedCounter
        {
            private readonly Dictionary<int, int> _index = new Dictionary<int, int>();
            private readonly List<(int Key, double Count)> _entries = new List<(int, double)>();

            public IReadOnlyList<(int Key, double Count)> Entries => _entries;

            public void Add(int key)
            {
                if (_index.TryGetValue(key, out var i)) _entries[i] = (key, _entries[i].Count + 1);
                else
                {
                    _index[key] = _entries.Count;
                    _entries.Add((key, 1));
                }
            }
        }

        /// <summary>Junta área e forma aos outros dados. HTML: _7.</summary>
        private static IReadOnlyList<PieceTraits> WithShape(IReadOnlyList<CutPiece> pieces, ColorFamily[] family,
            bool[] border, bool[] detail, IReadOnlyList<(int, double)>[] shares, double2[] centers,
            IReadOnlyList<int>[] neighbors, bool[] heavy)
        {
            var a = pieces.Select(p => p.Polygons.Aggregate(0.0, (acc, s) => acc + Polygons.Area(s))).ToArray();
            var sorted = a.OrderBy(x => x).ToArray();
            var median = sorted.Length > 0 ? sorted[sorted.Length / 2] : 0;
            var result = new PieceTraits[pieces.Count];
            for (var r = 0; r < pieces.Count; r++)
            {
                double s = 0, i = 0, n = 0;
                var c = 0;
                double l = centers[r].x, d = centers[r].y;
                foreach (var poly in pieces[r].Polygons)
                    foreach (var p in poly)
                    {
                        s += (p.x - l) * (p.x - l);
                        i += (p.y - d) * (p.y - d);
                        n += (p.x - l) * (p.y - d);
                        c++;
                    }
                var m = (s + i) / c;
                var h = (s * i - n * n) / ((double)c * c);
                var g = math.sqrt(math.max(0, m * m / 4 - h));
                double b = m / 2 + g, y = math.max(1e-6, m / 2 - g), x = math.sqrt(b / y);
                var shape = a[r] < .6 * median ? PieceShape.Small : x > 1.8 ? PieceShape.Elongated : PieceShape.Wide;
                result[r] = new PieceTraits(family[r], border[r], detail[r], shares[r], centers[r], neighbors[r],
                    heavy[r], a[r], shape);
            }
            return result;
        }

        /// <summary>Família com mais área; empate fica com a que apareceu antes; sem nenhuma, neutros. HTML: Ws, fam.</summary>
        private static ColorFamily Dominant(List<(ColorFamily Family, double Area)> famArea)
        {
            if (famArea.Count == 0) return ColorFamily.Neutrals;
            var best = famArea[0];
            foreach (var e in famArea)
                if (e.Area > best.Area) best = e;
            return best.Family;
        }

        /// <summary>
        /// Até 3 regiões com ao menos 8% do total, da maior para a menor (empate na ordem de chegada), com a fração
        /// arredondada a 0,01. HTML: Ga.
        /// </summary>
        private static IReadOnlyList<(int, double)> Shares(IReadOnlyList<(int Key, double Count)> entries)
        {
            var a = 0.0;
            foreach (var e in entries) a += e.Count;
            if (a == 0) return new (int, double)[0];
            return entries.Select(e => (e.Key, math.floor(e.Count / a * 100 + 0.5) / 100))
                .Where(e => e.Item2 >= .08).OrderByDescending(e => e.Item2).Take(3).ToList();
        }

        /// <summary>O valor no 60º percentil (índice ⌊n·0,6⌋ da lista ordenada); 0 sem valores. HTML: Ws/qa.</summary>
        private static double Percentile60(double[] values)
        {
            if (values.Length == 0) return 0;
            var sorted = values.OrderBy(x => x).ToArray();
            var i = (int)math.floor(values.Length * .6);
            return i < sorted.Length ? sorted[i] : 0;
        }

        /// <summary>O polígono de maior área (o primeiro, no empate). HTML: Ya.</summary>
        private static double2[] Largest(IReadOnlyList<double2[]> polys)
        {
            var best = polys[0];
            foreach (var p in polys)
                if (Polygons.Area(p) > Polygons.Area(best)) best = p;
            return best;
        }

        /// <summary>
        /// Ponto de dentro do polígono perto do centroide e longe das bordas, numa grade 11×11 da caixa. HTML: Js.
        /// </summary>
        private static double2 InteriorPoint(double2[] e)
        {
            double x0 = double.PositiveInfinity, y0 = double.PositiveInfinity, x1 = double.NegativeInfinity, y1 = double.NegativeInfinity;
            foreach (var p in e)
            {
                if (p.x < x0) x0 = p.x;
                if (p.y < y0) y0 = p.y;
                if (p.x > x1) x1 = p.x;
                if (p.y > y1) y1 = p.y;
            }
            var ct = Polygons.Centroid(e);
            double2? best = null;
            var s = double.PositiveInfinity;
            for (var i = 1; i < 12; i++)
                for (var n = 1; n < 12; n++)
                {
                    double c = x0 + (x1 - x0) * n / 12, l = y0 + (y1 - y0) * i / 12;
                    if (!Polygons.Contains(e, c, l)) continue;
                    var d = double.PositiveInfinity;
                    for (var h = 0; h < e.Length; h++)
                    {
                        var g = e[h];
                        var b = e[(h + 1) % e.Length];
                        d = math.min(d, Polygons.DistanceToSegment(c, l, g.x, g.y, b.x, b.y));
                    }
                    var m = (c - ct.x) * (c - ct.x) + (l - ct.y) * (l - ct.y) - d * d * 4;
                    if (m < s)
                    {
                        s = m;
                        best = new double2(c, l);
                    }
                }
            return best ?? e[0];
        }
    }
}
