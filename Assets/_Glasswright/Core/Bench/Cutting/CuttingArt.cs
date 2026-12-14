using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cutting
{
    /// <summary>
    /// D02 · o que a tela da mesa de corte desenha além da regra: a cor de cada família na folha (HTML: rep), os
    /// polígonos de cada molde e o contorno que o cortador de roda risca (HTML: gw10_bordas).
    /// </summary>
    public sealed class CuttingArt
    {
        /// <summary>A distância abaixo da qual a aresta é comum a dois polígonos da peça (HTML: gw10_bordas, 1,3 px).</summary>
        public const double SharedEdge = 1.3;

        private readonly Dictionary<int, IReadOnlyList<double2[]>> _polygons;
        private readonly Dictionary<int, IReadOnlyList<CutEdge>> _outlines = new Dictionary<int, IReadOnlyList<CutEdge>>();
        private readonly Dictionary<ColorFamily, string> _colors;

        /// <param name="glass">O desenho com as cores originais (HTML: r._cor0).</param>
        /// <param name="polygons">Os polígonos de cada peça, em px do desenho, pelo índice da peça (HTML: p.polys).</param>
        public CuttingArt(StainedGlass glass, IReadOnlyDictionary<int, IReadOnlyList<double2[]>> polygons)
        {
            _polygons = polygons.ToDictionary(p => p.Key, p => p.Value);
            _colors = glass.Regions.Select(r => ColorFamilies.Of(r.Color)).Distinct()
                .ToDictionary(f => f, f => FamilyColor(glass, f));
        }

        /// <summary>A cor da folha de cada família, antes da folha escolhida (HTML: rep).</summary>
        public string Color(ColorFamily family) => _colors.TryGetValue(family, out var c) ? c : "#FFFFFF";

        /// <summary>Os polígonos da peça <paramref name="piece"/>, em px do desenho.</summary>
        public IReadOnlyList<double2[]> Polygons(int piece) => _polygons[piece];

        /// <summary>O contorno da peça <paramref name="piece"/> (calculado uma vez, HTML: p._g10b).</summary>
        public IReadOnlyList<CutEdge> OutlineOf(int piece)
        {
            if (!_outlines.TryGetValue(piece, out var o)) _outlines[piece] = o = Outline(_polygons[piece]);
            return o;
        }

        /// <summary>
        /// A cor de maior área entre as regiões da família no desenho (HTML: rep[fm]; no empate, a primeira na ordem das
        /// regiões).
        /// </summary>
        public static string FamilyColor(StainedGlass glass, ColorFamily family)
        {
            var areas = new List<KeyValuePair<string, double>>();
            foreach (var r in glass.Regions)
            {
                if (ColorFamilies.Of(r.Color) != family) continue;
                var i = areas.FindIndex(p => p.Key == r.Color);
                var a = Cuts.Polygons.Area(r.Points);
                if (i < 0) areas.Add(new KeyValuePair<string, double>(r.Color, a));
                else areas[i] = new KeyValuePair<string, double>(r.Color, areas[i].Value + a);
            }
            return areas.OrderByDescending(p => p.Value).First().Key;
        }

        /// <summary>
        /// As arestas dos polígonos da peça que não são comuns a outro polígono dela: o meio da aresta fica a
        /// <see cref="SharedEdge"/> px ou mais de toda aresta dos outros (HTML: gw10_bordas).
        /// </summary>
        public static IReadOnlyList<CutEdge> Outline(IReadOnlyList<double2[]> polygons)
        {
            var edges = new List<CutEdge>();
            for (var a = 0; a < polygons.Count; a++)
            {
                var pa = polygons[a];
                for (var i = 0; i < pa.Length; i++)
                {
                    double2 s = pa[i], t = pa[(i + 1) % pa.Length], m = (s + t) / 2;
                    if (!Shared(polygons, a, m)) edges.Add(new CutEdge(s, t));
                }
            }
            return edges;
        }

        private static bool Shared(IReadOnlyList<double2[]> polygons, int self, double2 m)
        {
            for (var b = 0; b < polygons.Count; b++)
            {
                if (b == self) continue;
                var pb = polygons[b];
                for (var k = 0; k < pb.Length; k++)
                {
                    double2 u = pb[k], w = pb[(k + 1) % pb.Length];
                    if (Cuts.Polygons.DistanceToSegment(m.x, m.y, u.x, u.y, w.x, w.y) < SharedEdge) return true;
                }
            }
            return false;
        }
    }
}
