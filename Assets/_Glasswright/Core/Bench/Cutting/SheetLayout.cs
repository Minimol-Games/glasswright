using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cutting
{
    /// <summary>
    /// D02 · os moldes de uma cor arrumados na folha da mesa de corte, em prateleiras (HTML: gw10_mesaCorte, "até 16
    /// moldes por cor na folha"): as 16 maiores peças, das mais altas para as mais baixas, na maior escala (de 3,2,
    /// encolhendo 5% por vez) em que cabem na folha de 900 × 560; o resto a Ada já deixou cortado (vitrais grandes).
    /// </summary>
    public sealed class SheetLayout
    {
        /// <summary>A folha na mesa, em px da tela de 1920 × 1080 (HTML: FOL).</summary>
        public static readonly double4 Sheet = new double4(500, 178, 900, 560);

        /// <summary>Quantos moldes cabem numa folha (HTML: slice(0, 16)).</summary>
        public const int MaxPatterns = 16;

        /// <summary>O espaço entre os moldes e em volta deles (HTML: gap).</summary>
        public const double Gap = 14;

        private const double StartScale = 3.2, ScaleStep = .95, MinScale = .2;

        private SheetLayout(IReadOnlyList<SheetSpot> spots, double scale, double height, double usage, int total)
        {
            Spots = spots;
            Scale = scale;
            Height = height;
            Usage = usage;
            Total = total;
        }

        /// <summary>Os moldes na folha, na ordem do arrumar (HTML: itens).</summary>
        public IReadOnlyList<SheetSpot> Spots { get; }

        /// <summary>A escala dos moldes na folha (HTML: sc).</summary>
        public double Scale { get; }

        /// <summary>Até onde as prateleiras vão, em px da folha (HTML: alt).</summary>
        public double Height { get; }

        /// <summary>Quanto da folha vai para o vitral, de 0 a 1 (HTML: usa).</summary>
        public double Usage { get; }

        /// <summary>Quantas peças a cor tem (HTML: total).</summary>
        public int Total { get; }

        /// <summary>Quantos moldes estão na folha (HTML: n).</summary>
        public int Count => Spots.Count;

        /// <summary>Quantas peças a Ada já deixou cortadas no monte (HTML: pre).</summary>
        public int PreCut => Total - Count;

        /// <summary>Arruma os moldes de uma cor, na ordem das peças da mesa.</summary>
        public static SheetLayout Arrange(IEnumerable<CutPattern> patterns)
        {
            // O sort do JS é estável, como o OrderBy.
            var all = patterns.OrderByDescending(p => p.Area).ToList();
            var onSheet = all.Take(MaxPatterns).OrderByDescending(p => p.Bounds.w).ToList();
            var scale = StartScale;
            var (spots, height) = Shelve(onSheet, scale);
            while ((height > Sheet.w || spots.Any(s => s.Width > Sheet.z - 2 * Gap)) && scale > MinScale)
            {
                scale *= ScaleStep;
                (spots, height) = Shelve(onSheet, scale);
            }
            var area = 0.0;
            foreach (var p in onSheet) area += p.Area;
            return new SheetLayout(spots, scale, height, area * scale * scale / (Sheet.z * Sheet.w), all.Count);
        }

        // HTML: arrumar(sc).
        private static (List<SheetSpot>, double) Shelve(IReadOnlyList<CutPattern> patterns, double scale)
        {
            double x = Gap, y = Gap, line = 0;
            var spots = new List<SheetSpot>(patterns.Count);
            foreach (var p in patterns)
            {
                double w = p.Bounds.z * scale, h = p.Bounds.w * scale;
                if (x + w + Gap > Sheet.z)
                {
                    x = Gap;
                    y += line + Gap;
                    line = 0;
                }
                spots.Add(new SheetSpot(p, x, y, w, h));
                x += w + Gap;
                line = math.max(line, h);
            }
            return (spots, y + line + Gap);
        }
    }
}
