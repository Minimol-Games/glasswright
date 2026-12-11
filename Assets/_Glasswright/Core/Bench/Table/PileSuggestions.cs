using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D08 · as sugestões de montes da mesa, para "Sugerir montes…" e "Arrumar a mesa" (HTML: o0, qc, _t, Ic, z7, W9):
    /// as peças que podem ir (as soltas e as dos montes automáticos) e os grupos pela forma e pela cor deste vitral, na
    /// ordem da janela. Uma peça que cabe em dois grupos marcados vai para o de cima. O aplicar fica com os montes
    /// (<see cref="TablePiles.ApplySuggestions"/>).
    /// </summary>
    public sealed class PileSuggestions
    {
        // HTML: Pc, a cor da amostra de cada grupo pela forma (e de duas cores); "#C8B89A" sem ela.
        private static readonly Dictionary<PileBaseKind, string> KindSwatch = new Dictionary<PileBaseKind, string>
        {
            { PileBaseKind.Corner, "#E6B24C" }, { PileBaseKind.Border, "#D9C49A" }, { PileBaseKind.Mixed, "#9C8FB8" },
            { PileBaseKind.Detail, "#E9DEC6" }, { PileBaseKind.Lead, "#5A5866" }, { PileBaseKind.Glass, "#8FB7C9" },
            { PileBaseKind.Tabs, "#C8B89A" }, { PileBaseKind.Size, "#BFB3A0" }, { PileBaseKind.Ring, "#D8A657" },
            { PileBaseKind.Figure, "#9DB7DA" },
        };

        private static readonly (PieceShape form, string name)[] Sizes =
        {
            (PieceShape.Small, "pequenas"), (PieceShape.Elongated, "alongadas"), (PieceShape.Wide, "largas"),
        };

        private readonly List<TablePiece> _candidates;
        private readonly List<PileSuggestionGroup> _groups = new List<PileSuggestionGroup>();

        private PileSuggestions(List<TablePiece> candidates) => _candidates = candidates;

        /// <summary>As peças que podem ir para os montes, na ordem da mesa (HTML: candidatas).</summary>
        public IReadOnlyList<TablePiece> Candidates => _candidates;

        /// <summary>Os grupos, só os que têm alguma candidata, na ordem da janela (HTML: grupos).</summary>
        public IReadOnlyList<PileSuggestionGroup> Groups => _groups;

        /// <summary>
        /// Na Estrutura com vidro ainda na caixa: os vidros só entram depois que a rede de chumbo fecha (HTML: aviso
        /// "vidrosDepois").
        /// </summary>
        public bool GlassLater { get; private set; }

        /// <summary>
        /// Os grupos da mesa (HTML: o0): pela forma (chumbo na Estrutura, cantos, bordas, anéis do radial, detalhes,
        /// figuras e abas do clássico, ou tamanhos no chumbo e na Estrutura, e os vidros da Estrutura) e pela cor (duas
        /// cores e os grupos da paleta). As candidatas são as peças fora do lugar, à vista, fora da caixa da Estrutura e
        /// soltas ou num monte automático.
        /// </summary>
        public static PileSuggestions For(BenchTable table, bool byColor, bool byShape)
        {
            var kind = table.Kind;
            var s = new PileSuggestions(table.Pieces.Where(d => !d.Placed && !d.Hidden && !d.InCleaningTray &&
                                                                !table.Boxed(d) && (d.Pile == null || d.Pile.Auto))
                .ToList());
            var glass = s._candidates.Where(d => !d.IsLead).ToList();
            var n = s._groups;

            void Add(PileBase b, System.Func<TablePiece, bool> test, bool marked, string swatch,
                PileSuggestionSection section) =>
                n.Add(new PileSuggestionGroup(b, test, marked, swatch ?? (KindSwatch.TryGetValue(b.Kind, out var c)
                    ? c
                    : "#C8B89A"), section));

            const PileSuggestionSection shape = PileSuggestionSection.Shape;
            if (byShape)
            {
                if (kind == CutKind.Structure) Add(new PileBase(PileBaseKind.Lead), d => d.IsLead, true, null, shape);
                Add(new PileBase(PileBaseKind.Corner), table.IsCorner, true, null, shape);
                Add(new PileBase(PileBaseKind.Border), d => !d.IsLead && d.Shape.Border, true, null, shape);
                if (kind == CutKind.Radial)
                    for (var r = 0; r < table.RingCount; r++)
                    {
                        var ring = r;
                        Add(new PileBase(PileBaseKind.Ring, r + 1), d => d.Shape.Ring == ring, !byColor,
                            TablePiles.Palette[r % TablePiles.Palette.Count], shape);
                    }
                Add(new PileBase(PileBaseKind.Detail), d => !d.IsLead && d.Shape.Detail, false, null, shape);
                if (kind == CutKind.Classic && glass.Any(d => d.Shape.Figure))
                    Add(new PileBase(PileBaseKind.Figure), d => !d.IsLead && d.Shape.Figure, false, null, shape);
                if (kind == CutKind.Classic && glass.Any(d => d.Shape.Tabs != null))
                    for (var t = 1; t <= 4; t++)
                    {
                        var tabs = t;
                        Add(new PileBase(PileBaseKind.Tabs, t), d => !d.IsLead && d.Shape.Tabs is int a &&
                                                                    math.max(1, math.min(4, a)) == tabs,
                            !byColor, null, shape);
                    }
                else if (kind == CutKind.Lead || kind == CutKind.Structure)
                    foreach (var (form, name) in Sizes)
                        Add(new PileBase(PileBaseKind.Size, size: name), d => !d.IsLead && d.Shape.Form == form,
                            !byColor, null, shape);
                if (kind == CutKind.Structure) Add(new PileBase(PileBaseKind.Glass), d => !d.IsLead, false, null, shape);
            }

            if (byColor)
            {
                Add(new PileBase(PileBaseKind.Mixed), d => !d.IsLead && table.ColorOf(d).mixed, true, null,
                    PileSuggestionSection.Color);
                foreach (var g in ColorGroups(table, glass.Where(d => !table.ColorOf(d).mixed).ToList()))
                {
                    var set = new HashSet<TablePiece>(g.Pieces);
                    Add(g.Base, set.Contains, true, g.Hex, PileSuggestionSection.Color);
                }
            }

            n.RemoveAll(g => !s._candidates.Any(g.Fits));
            for (var i = 0; i < n.Count; i++) n[i].Pattern = i % 7;
            s.GlassLater = kind == CutKind.Structure && table.Pieces.Any(d => !d.IsLead && !d.Placed && table.Boxed(d));
            return s;
        }

        /// <summary>
        /// As peças que vão para o grupo ao criar: cada candidata vai para o primeiro grupo marcado em que cabe (HTML:
        /// z7). Vazio se o grupo não está marcado.
        /// </summary>
        public IReadOnlyList<TablePiece> Assigned(PileSuggestionGroup group) =>
            _candidates.Where(p => _groups.FirstOrDefault(g => g.Marked && g.Fits(p)) == group).ToList();

        /// <summary>
        /// A prévia do grupo e a contagem na janela: as candidatas que cabem nele e em nenhum grupo marcado acima,
        /// marcado ou não (HTML: W9).
        /// </summary>
        public IReadOnlyList<TablePiece> Preview(PileSuggestionGroup group)
        {
            var above = _groups.TakeWhile(g => g != group).Where(g => g.Marked).ToList();
            return _candidates.Where(p => group.Fits(p) && !above.Any(g => g.Fits(p))).ToList();
        }

        /// <summary>
        /// O botão "Criar": quantos grupos marcados têm peças na prévia e quantas peças somam (HTML: L2, n1 e R2).
        /// </summary>
        public (int piles, int pieces) Totals()
        {
            int piles = 0, pieces = 0;
            foreach (var g in _groups)
            {
                if (!g.Marked) continue;
                var c = Preview(g).Count;
                if (c == 0) continue;
                piles++;
                pieces += c;
            }
            return (piles, pieces);
        }

        private sealed class Cluster
        {
            public double[] Lab;
            public int N;
            public List<TablePiece> Pieces;
        }

        private sealed class ColorGroup
        {
            public string Hex;
            public List<TablePiece> Pieces;
            public string Tag;
            public double L;
            public PileBase Base;
        }

        // HTML: qc, as cores do vitral juntadas no Lab até ficarem 7 grupos ou nenhum par a menos de 13; os grupos
        // pequenos (< max(2, 2,5% das peças)) vão para o mais perto; um grupo grande se parte pelas etiquetas.
        private static List<ColorGroup> ColorGroups(BenchTable table, List<TablePiece> a)
        {
            var o = a.Count;
            if (o == 0) return new List<ColorGroup>();
            var byHex = new Dictionary<string, Cluster>();
            var r = new List<Cluster>();
            foreach (var l in a)
            {
                var hex = table.ColorOf(l).hex;
                if (!byHex.TryGetValue(hex, out var m))
                {
                    m = new Cluster { Lab = GlassLab.Of(hex), N = 0, Pieces = new List<TablePiece>() };
                    byHex[hex] = m;
                    r.Add(m);
                }
                m.N++;
                m.Pieces.Add(l);
            }

            void Merge(int l, int d)
            {
                Cluster m = r[l], h = r[d];
                var g = m.N + h.N;
                var lab = new double[3];
                for (var x = 0; x < 3; x++) lab[x] = (m.Lab[x] * m.N + h.Lab[x] * h.N) / g;
                r[l] = new Cluster { Lab = lab, N = g, Pieces = m.Pieces.Concat(h.Pieces).ToList() };
                r.RemoveAt(d);
            }

            while (r.Count > 1)
            {
                int bi = -1, bj = -1;
                var bd = double.PositiveInfinity;
                for (var g = 0; g < r.Count; g++)
                for (var b = g + 1; b < r.Count; b++)
                {
                    var y = GlassLab.Distance(r[g].Lab, r[b].Lab);
                    if (y < bd)
                    {
                        bd = y;
                        bi = g;
                        bj = b;
                    }
                }
                if (r.Count > 7 || bd < 13) Merge(bi, bj);
                else break;
            }

            var small = math.max(2, (int)math.floor(o * .025 + .5));
            for (var l = 0; l < 40 && r.Count > 1; l++)
            {
                var d = r.FindIndex(g => g.N < small);
                if (d < 0) break;
                var m = -1;
                var h = double.PositiveInfinity;
                for (var b = 0; b < r.Count; b++)
                {
                    if (b == d) continue;
                    var y = GlassLab.Distance(r[b].Lab, r[d].Lab);
                    if (y < h)
                    {
                        h = y;
                        m = b;
                    }
                }
                Merge(math.min(d, m), math.max(d, m));
            }

            var c = new List<ColorGroup>();
            foreach (var l in r)
            {
                if (l.N > o * .45 && r.Count < 7 && l.N >= 12)
                {
                    var tags = new List<string>();
                    var byTag = new Dictionary<string, List<TablePiece>>();
                    foreach (var p in l.Pieces)
                    {
                        var g = table.ColorOf(p).tag ?? "-";
                        if (!byTag.TryGetValue(g, out var list))
                        {
                            byTag[g] = list = new List<TablePiece>();
                            tags.Add(g);
                        }
                        list.Add(p);
                    }
                    var parts = tags.Where(t => t != "-" && byTag[t].Count >= math.max(4, l.N * .12))
                        .OrderByDescending(t => byTag[t].Count).Take(7 - r.Count + 1).ToList();
                    if (parts.Count >= 2)
                    {
                        var index = new Dictionary<TablePiece, int>();
                        for (var y = 0; y < parts.Count; y++)
                            foreach (var x in byTag[parts[y]])
                                index[x] = y;
                        var split = parts.Select(_ => new List<TablePiece>()).ToList();
                        foreach (var b in l.Pieces) split[index.TryGetValue(b, out var k) ? k : 0].Add(b);
                        foreach (var b in split) c.Add(Group(table, b));
                        continue;
                    }
                }
                c.Add(Group(table, l.Pieces));
            }

            c = c.OrderByDescending(x => x.Pieces.Count).ToList();
            Name(c);
            return c;
        }

        // HTML: _t, a cor mais comum e a etiqueta de ao menos 60% das peças.
        private static ColorGroup Group(BenchTable table, List<TablePiece> a)
        {
            var hexes = new List<string>();
            var hexN = new Dictionary<string, int>();
            var tags = new List<string>();
            var tagN = new Dictionary<string, int>();
            foreach (var n in a)
            {
                var (h, t, _) = table.ColorOf(n);
                if (!hexN.ContainsKey(h))
                {
                    hexN[h] = 0;
                    hexes.Add(h);
                }
                hexN[h]++;
                if (t == null) continue;
                if (!tagN.ContainsKey(t))
                {
                    tagN[t] = 0;
                    tags.Add(t);
                }
                tagN[t]++;
            }
            var hex = hexes.OrderByDescending(h => hexN[h]).First();
            var tag = tags.OrderByDescending(t => tagN[t]).FirstOrDefault();
            var count = tag == null ? 0 : tagN[tag];
            return new ColorGroup
            {
                Hex = hex, Pieces = a, Tag = count >= a.Count * .6 ? tag : null, L = GlassLab.Of(hex)[0],
            };
        }

        // HTML: Ic, o nome dos grupos de cor (do fundo, da moldura, a etiqueta ou a cor); com o mesmo nome, a etiqueta
        // ganha a cor, e os outros viram claros e escuros (dois) ou se numeram (três ou mais), do mais claro.
        private static void Name(List<ColorGroup> e)
        {
            foreach (var t in e)
            {
                var r = PileBase.ColorName(t.Hex);
                t.Base = t.Tag == "fundo" ? new PileBase(PileBaseKind.Background, color: r)
                    : t.Tag == "borda" ? new PileBase(PileBaseKind.Frame, color: r)
                    : t.Tag != null ? new PileBase(PileBaseKind.Tag, color: r, tag: t.Tag)
                    : new PileBase(PileBaseKind.Color, color: r);
            }

            var keys = new List<string>();
            var same = new Dictionary<string, List<ColorGroup>>();
            foreach (var t in e)
            {
                var k = t.Base.Kind == PileBaseKind.Tag ? "tag:" + t.Base.Tag : t.Base.Kind + ":" + t.Base.Color;
                if (!same.TryGetValue(k, out var list))
                {
                    same[k] = list = new List<ColorGroup>();
                    keys.Add(k);
                }
                list.Add(t);
            }

            foreach (var k in keys)
            {
                var t = same[k];
                if (t.Count < 2) continue;
                if (t[0].Base.Kind == PileBaseKind.Tag && t.Select(x => x.Base.Color).Distinct().Count() == t.Count)
                {
                    foreach (var x in t) x.Base = x.Base.Colored();
                    continue;
                }
                t = t.OrderByDescending(x => x.L).ToList();
                if (t.Count == 2)
                {
                    t[0].Base = t[0].Base.WithShade(PileShade.Light);
                    t[1].Base = t[1].Base.WithShade(PileShade.Dark);
                }
                else
                    for (var i = 0; i < t.Count; i++)
                        t[i].Base = t[i].Base.WithNumber(i + 1);
            }
        }
    }
}
