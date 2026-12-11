using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · o que a mesa precisa saber da forma de uma peça para espalhar e encaixar (HTML: it(), peça com tipo, cx,
    /// cy, bbBruto e anel). As peças da mesa seguem a ordem do it(): as tiras de chumbo do corte de estrutura antes do
    /// vidro.
    /// </summary>
    public sealed class TablePieceShape
    {
        public TablePieceShape(int index, bool isLead, int sourceIndex, double2 center, double4 rawBounds, int? ring,
            IReadOnlyList<double2[]> paths, double2[] hull = null, double hitRadius = 0, double leadWidth = 0,
            IReadOnlyList<int> neighbors = null, bool border = false, string id = null, bool heavyLead = false,
            string color = null, PieceTraitsForPiles piles = null, string glassKind = null,
            ColorFamily? family = null)
        {
            Color = color;
            GlassKind = glassKind;
            Family = family;
            var t = piles ?? PieceTraitsForPiles.None;
            Tag = t.Tag;
            Mixed = t.Mixed;
            Detail = t.Detail;
            Figure = t.Figure;
            Tabs = t.Tabs;
            Form = t.Form;
            Id = id;
            Border = border;
            HeavyLead = heavyLead;
            // HTML: it, area: no vidro a soma de Fa dos polígonos; na tira de chumbo, a caixa bruta · ,2.
            Area = isLead ? rawBounds.z * rawBounds.w * .2 : paths.Sum(HtmlArea);
            Index = index;
            IsLead = isLead;
            SourceIndex = sourceIndex;
            Center = center;
            RawBounds = rawBounds;
            Ring = ring;
            Paths = paths;
            Hull = hull;
            HitRadius = hitRadius;
            LeadWidth = leadWidth;
            Neighbors = neighbors ?? System.Array.Empty<int>();
        }

        /// <summary>
        /// D08 · o tipo de vidro da peça (catedral, opalescente, martelado…): o da primeira região do desenho que contém o
        /// centro da peça, ou catedral; null no chumbo (HTML: ftq_nomeVidro, _som.vidro).
        /// </summary>
        public string GlassKind { get; }

        /// <summary>D08 · a família de cor da peça de vidro; null no chumbo (HTML: fam).</summary>
        public ColorFamily? Family { get; }

        /// <summary>
        /// D08 · a cor da peça de vidro em hex: a da região que mais ocupa a peça, ou a da família sem região; null no
        /// chumbo (HTML: l6(v, peça).hex).
        /// </summary>
        public string Color { get; }

        /// <summary>
        /// D08 · a etiqueta da região que mais ocupa a peça: "fundo" para as do fundo, "anel_deco" para anel1…anel9, ou
        /// null (HTML: l6(v, peça).tag, jc).
        /// </summary>
        public string Tag { get; }

        /// <summary>
        /// D08 · peça de duas cores: a segunda região ocupa ao menos ,34 e está a mais de 26 da primeira no Lab (HTML:
        /// l6(v, peça).mista).
        /// </summary>
        public bool Mixed { get; }

        /// <summary>D08 · a peça tem detalhe (olho, bico, vidro pintado…) (HTML: detalhe).</summary>
        public bool Detail { get; }

        /// <summary>D08 · peça figurativa do clássico (HTML: !!figura).</summary>
        public bool Figure { get; }

        /// <summary>D08 · as abas da peça do clássico, ou null (HTML: abas).</summary>
        public int? Tabs { get; }

        /// <summary>D08 · pequena, alongada ou larga (HTML: forma).</summary>
        public PieceShape Form { get; }

        /// <summary>Id da peça, "&lt;vitral&gt;-&lt;corte&gt;&lt;tamanho&gt;-&lt;índice&gt;" (HTML: peca.id).</summary>
        public string Id { get; }

        /// <summary>Posição na lista da mesa (HTML: peca.i).</summary>
        public int Index { get; }

        /// <summary>Tira de chumbo do corte de estrutura (HTML: tipo "chumbo"); senão, vidro.</summary>
        public bool IsLead { get; }

        /// <summary>Índice em <see cref="BenchCut.Panels"/> (chumbo) ou em <see cref="BenchCut.Pieces"/> (vidro).</summary>
        public int SourceIndex { get; }

        /// <summary>Centro da peça no desenho (HTML: cx, cy).</summary>
        public double2 Center { get; }

        /// <summary>Caixa dos polígonos (ou das linhas) no desenho: x, y, largura, altura (HTML: bbBruto).</summary>
        public double4 RawBounds { get; }

        /// <summary>Anel do corte radial, ou null (HTML: anel).</summary>
        public int? Ring { get; }

        /// <summary>Polígonos do vidro, ou linhas da tira de chumbo, no desenho (HTML: polys ou linhas).</summary>
        public IReadOnlyList<double2[]> Paths { get; }

        /// <summary>Casco convexo das linhas da tira, alargado, onde o clique pega a tira (HTML: casco); null no vidro.</summary>
        public double2[] Hull { get; }

        /// <summary>Distância das linhas da tira que ainda pega (HTML: raioHit); 0 no vidro.</summary>
        public double HitRadius { get; }

        /// <summary>Largura do chumbo do vitral (HTML: v.largura_chumbo); 0 no vidro.</summary>
        public double LeadWidth { get; }

        /// <summary>Área da peça em px² do desenho, para a arrumação em grade (HTML: area).</summary>
        public double Area { get; }

        // HTML: Fa, a fórmula dos trapézios a partir da aresta (último, primeiro). A ordem das contas importa: áreas
        // iguais no HTML decidem pela ordem das peças na arrumação em grade (sort estável).
        private static double HtmlArea(double2[] e)
        {
            double a = 0;
            for (int o = 0, t = e.Length - 1; o < e.Length; t = o++) a += (e[t].x + e[o].x) * (e[t].y - e[o].y);
            return math.abs(a / 2);
        }

        /// <summary>Peça de vidro que toca a borda do vitral (HTML: borda); falso nas tiras.</summary>
        public bool Border { get; }

        /// <summary>
        /// D08 · peça de vidro entre as 40% com mais chumbo para o seu tamanho (HTML: chumbo, o filtro "Ver só:
        /// chumbo"); falso nas tiras, que no HTML não têm o campo.
        /// </summary>
        public bool HeavyLead { get; }

        /// <summary>
        /// As peças de vidro vizinhas no desenho, por índice da mesa (HTML: viz, deslocado pelas tiras de chumbo como
        /// em ftq_vizinhas); vazio nas tiras.
        /// </summary>
        public IReadOnlyList<int> Neighbors { get; }

        /// <summary>As peças de <paramref name="cut"/> do vitral <paramref name="glass"/>, na ordem da mesa.</summary>
        public static IReadOnlyList<TablePieceShape> For(StainedGlass glass, BenchCut cut)
        {
            // HTML: it, chumbo: raioHit = largura_chumbo·1,7 + 2; casco = jn(linhas, (largura_chumbo || 3)·1,2).
            var leadWidth = glass.LeadWidth != 0 ? glass.LeadWidth : 3;
            var hitRadius = glass.LeadWidth * 1.7 + 2;
            var shapes = new List<TablePieceShape>(cut.Panels.Count + cut.Pieces.Count);
            for (var k = 0; k < cut.Panels.Count; k++)
            {
                var b = Bounds(cut.Panels[k].Lines, out _);
                var center = LeadCenter(cut.Panels[k].Lines);
                var lines = cut.Panels[k].Lines;
                shapes.Add(new TablePieceShape(shapes.Count, true, k, center, b, null, lines,
                    ExpandedHull(lines, leadWidth * 1.2), hitRadius, glass.LeadWidth, id: cut.PanelIds[k]));
            }

            for (var k = 0; k < cut.Pieces.Count; k++)
            {
                var p = cut.Pieces[k];
                var bounds = Bounds(p.Piece.Polygons, out _);
                var neighbors = new List<int>(p.Traits.Neighbors.Count);
                foreach (var n in p.Traits.Neighbors) neighbors.Add(n + cut.Panels.Count);
                shapes.Add(new TablePieceShape(shapes.Count, false, k, p.Traits.Center, bounds, p.Piece.Ring,
                    p.Piece.Polygons, neighbors: neighbors, border: p.Traits.TouchesBorder, id: p.Id,
                    heavyLead: p.Traits.HeavyLead, color: PieceColor(glass, p.Traits),
                    piles: PileTraits(glass, p), glassKind: GlassKindOf(glass, p.Traits), family: p.Traits.Family));
            }

            return shapes;
        }

        // D08 · HTML: l6 (tag com jc, mista) e os campos detalhe, figura, abas e forma da peça.
        private static PieceTraitsForPiles PileTraits(StainedGlass glass, BenchPiece p)
        {
            string tag = null;
            var mixed = false;
            var shares = p.Traits.RegionShares;
            if (shares.Count > 0 && shares[0].Region < glass.Regions.Count)
            {
                var first = glass.Regions[shares[0].Region];
                tag = first.Tag == null ? null
                    : first.Tag.StartsWith("fundo", System.StringComparison.Ordinal) ? "fundo"
                    : System.Text.RegularExpressions.Regex.IsMatch(first.Tag, @"^anel\d$") ? "anel_deco" : first.Tag;
                mixed = shares.Count > 1 && shares[1].Share >= .34 && shares[1].Region < glass.Regions.Count &&
                        GlassLab.Distance(GlassLab.Of(first.Color), GlassLab.Of(glass.Regions[shares[1].Region].Color)) > 26;
            }
            return new PieceTraitsForPiles(tag, mixed, p.Traits.HasDetail, p.Piece.Figure != null, p.Piece.Tabs,
                p.Traits.Shape);
        }

        // D08 · HTML: ftq_nomeVidro (e hs, _som.vidro): o vidro da primeira região do desenho que contém o centro da
        // peça; senão catedral. O ramo de p.regioes do HTML nunca vale na mesa: a peça da mesa não guarda regioes.
        private static string GlassKindOf(StainedGlass glass, PieceTraits traits)
        {
            const string fallback = "catedral";
            var c = traits.Center;
            foreach (var region in glass.Regions)
                if (Polygons.Contains(region.Points, c.x, c.y))
                    return string.IsNullOrEmpty(region.Glass) ? fallback : region.Glass;
            return fallback;
        }

        // HTML: l6, a cor da primeira região de regs, ou x7[fam] (neutros sem família).
        private static string PieceColor(StainedGlass glass, PieceTraits traits)
        {
            if (traits.RegionShares.Count > 0 && traits.RegionShares[0].Region < glass.Regions.Count)
                return glass.Regions[traits.RegionShares[0].Region].Color;
            return traits.Family switch
            {
                ColorFamily.Reds => "#C23A4A",
                ColorFamily.Yellows => "#F2C94C",
                ColorFamily.Greens => "#3E9A5E",
                ColorFamily.Blues => "#3A6FC8",
                ColorFamily.Purples => "#7D4BB0",
                _ => "#DCD6CA",
            };
        }

        /// <summary>
        /// O centro de uma tira de chumbo: o meio da caixa das linhas, arredondado a 0,1 px (HTML: it, chumbo: cx =
        /// Math.round((x0 + x1)·5)/10, com o x1 medido, não x0 + largura).
        /// </summary>
        public static double2 LeadCenter(IReadOnlyList<double2[]> lines)
        {
            var b = Bounds(lines, out var max);
            return new double2(math.floor((b.x + max.x) * 5 + .5) / 10, math.floor((b.y + max.y) * 5 + .5) / 10);
        }

        /// <summary>
        /// Casco convexo dos pontos (cadeia monótona, de baixo para cima e de volta), cada vértice afastado
        /// <paramref name="grow"/> do centroide dos vértices (HTML: jn).
        /// </summary>
        public static double2[] ExpandedHull(IReadOnlyList<double2[]> paths, double grow)
        {
            var pts = new List<double2>();
            foreach (var path in paths) pts.AddRange(path);
            pts.Sort((l, d) => l.x != d.x ? l.x.CompareTo(d.x) : l.y.CompareTo(d.y));
            if (pts.Count < 3) return pts.ToArray();
            static double Cross(double2 l, double2 d, double2 m) => (d.x - l.x) * (m.y - l.y) - (d.y - l.y) * (m.x - l.x);
            var lower = new List<double2>();
            foreach (var l in pts)
            {
                while (lower.Count >= 2 && Cross(lower[lower.Count - 2], lower[lower.Count - 1], l) <= 0)
                    lower.RemoveAt(lower.Count - 1);
                lower.Add(l);
            }

            var upper = new List<double2>();
            for (var k = pts.Count - 1; k >= 0; k--)
            {
                var d = pts[k];
                while (upper.Count >= 2 && Cross(upper[upper.Count - 2], upper[upper.Count - 1], d) <= 0)
                    upper.RemoveAt(upper.Count - 1);
                upper.Add(d);
            }

            lower.RemoveAt(lower.Count - 1);
            upper.RemoveAt(upper.Count - 1);
            lower.AddRange(upper);
            if (grow == 0) return lower.ToArray();
            double cx = 0, cy = 0;
            foreach (var p in lower)
            {
                cx += p.x;
                cy += p.y;
            }

            cx /= lower.Count;
            cy /= lower.Count;
            var hull = new double2[lower.Count];
            for (var k = 0; k < hull.Length; k++)
            {
                double m = lower[k].x - cx, h = lower[k].y - cy;
                var g = Polygons.Hypot(m, h);
                if (g == 0) g = 1;
                hull[k] = new double2(lower[k].x + m / g * grow, lower[k].y + h / g * grow);
            }

            return hull;
        }

        private static double4 Bounds(IReadOnlyList<double2[]> paths, out double2 max)
        {
            double x0 = double.PositiveInfinity, y0 = double.PositiveInfinity;
            double x1 = double.NegativeInfinity, y1 = double.NegativeInfinity;
            foreach (var path in paths)
            foreach (var p in path)
            {
                x0 = math.min(x0, p.x);
                y0 = math.min(y0, p.y);
                x1 = math.max(x1, p.x);
                y1 = math.max(y1, p.y);
            }

            max = new double2(x1, y1);
            return new double4(x0, y0, x1 - x0, y1 - y0);
        }
    }
}
