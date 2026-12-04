using System.Collections.Generic;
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
        public TablePieceShape(int index, bool isLead, int sourceIndex, double2 center, double4 rawBounds, int? ring)
        {
            Index = index;
            IsLead = isLead;
            SourceIndex = sourceIndex;
            Center = center;
            RawBounds = rawBounds;
            Ring = ring;
        }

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

        /// <summary>As peças de <paramref name="cut"/> na ordem da mesa.</summary>
        public static IReadOnlyList<TablePieceShape> For(BenchCut cut)
        {
            var shapes = new List<TablePieceShape>(cut.Panels.Count + cut.Pieces.Count);
            for (var k = 0; k < cut.Panels.Count; k++)
            {
                var b = Bounds(cut.Panels[k].Lines, out var max);
                // HTML: it, chumbo: cx = Math.round((x0 + x1)·5)/10, com o x1 medido (não x0 + largura)
                var center = new double2(math.floor((b.x + max.x) * 5 + .5) / 10,
                    math.floor((b.y + max.y) * 5 + .5) / 10);
                shapes.Add(new TablePieceShape(shapes.Count, true, k, center, b, null));
            }

            for (var k = 0; k < cut.Pieces.Count; k++)
            {
                var p = cut.Pieces[k];
                var bounds = Bounds(p.Piece.Polygons, out _);
                shapes.Add(new TablePieceShape(shapes.Count, false, k, p.Traits.Center, bounds, p.Piece.Ring));
            }

            return shapes;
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
