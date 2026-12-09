using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · onde fica o sprite de uma peça de vidro e em que resolução (HTML: a6). A caixa é a dos polígonos da peça
    /// (bbBruto) com folga de 4 px lógicos de cada lado; a escala é a da mesa vezes a qualidade, limitada como a arte
    /// do vitral (d5); o sprite tem ceil(caixa · k) px.
    /// </summary>
    public sealed class PieceSpriteLayout
    {
        private const double BoardSide = 760; // HTML: o vitral cabe num quadrado de 760 px lógicos (C7, s)
        private const double Padding = 4;     // HTML: a6, i = 4 / s

        private PieceSpriteLayout(double x, double y, double width, double height, double k)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            K = k;
            PixelWidth = (int)math.ceil(width * k);
            PixelHeight = (int)math.ceil(height * k);
        }

        /// <summary>Canto da caixa com folga, em px do desenho (HTML: peca.bb).</summary>
        public double X { get; }

        public double Y { get; }

        public double Width { get; }

        public double Height { get; }

        /// <summary>Px do sprite por px do desenho (HTML: m.k).</summary>
        public double K { get; }

        /// <summary>Tamanho do sprite em px (HTML: m.W, m.H).</summary>
        public int PixelWidth { get; }

        public int PixelHeight { get; }

        /// <summary>Raio do desfoque do verso desta peça, em px do sprite (HTML: f9).</summary>
        public int BackBlur => BackBlurFor(PixelWidth);

        /// <summary>HTML: f9, blur(max(1, round(largura do sprite / 140)) px).</summary>
        public static int BackBlurFor(int spriteWidth) => (int)math.max(1, math.floor(spriteWidth / 140.0 + .5));

        /// <summary>Px lógicos da mesa por px do desenho: o vitral cabe em 760 × 760 (HTML: C7, s).</summary>
        public static double BoardScale(StainedGlass glass) =>
            math.min(BoardSide / glass.Width, BoardSide / glass.Height);

        /// <summary>O sprite da peça na qualidade <paramref name="quality"/> (HTML: a6 com s da mesa e q).</summary>
        public static PieceSpriteLayout For(StainedGlass glass, CutPiece piece, double quality) =>
            FromPoints(glass, piece.Polygons, quality);

        /// <summary>O sprite de uma peça de vidro pelos polígonos dela (HTML: a6, a caixa bb).</summary>
        public static PieceSpriteLayout ForPaths(StainedGlass glass, IReadOnlyList<double2[]> paths, double quality) =>
            FromPoints(glass, paths, quality);

        /// <summary>
        /// O sprite de uma tira de chumbo do corte de estrutura (HTML: a6 com tipo "chumbo"): a caixa é a das linhas do
        /// painel (bbBruto das tiras).
        /// </summary>
        public static PieceSpriteLayout ForLines(StainedGlass glass, IReadOnlyList<double2[]> lines, double quality) =>
            FromPoints(glass, lines, quality);

        private static PieceSpriteLayout FromPoints(StainedGlass glass, IReadOnlyList<double2[]> paths, double quality)
        {
            var s = BoardScale(glass);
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
            var i = Padding / s;
            // HTML: d5, a mesma escala máxima da arte do vitral (lado maior até 2700 px).
            var k = math.min(s * quality, 2700 / math.max(glass.Width, glass.Height));
            return new PieceSpriteLayout(x0 - i, y0 - i, x1 - x0 + i * 2, y1 - y0 + i * 2, k);
        }

        /// <summary>
        /// As arestas da peça que não encostam em outro polígono dela (ponto médio a menos de 1,3 px de uma aresta de
        /// outro polígono), na ordem dos polígonos: a borda de fora, que ganha o acabamento lixado no corte de chumbo
        /// dos desenhos v10. HTML: gw10_bordas.
        /// </summary>
        public static List<(double2 a, double2 b)> ExternalEdges(CutPiece piece)
        {
            var polys = piece.Polygons;
            var result = new List<(double2, double2)>();
            for (var a = 0; a < polys.Count; a++)
            {
                var pa = polys[a];
                for (var i = 0; i < pa.Length; i++)
                {
                    var s = pa[i];
                    var t = pa[(i + 1) % pa.Length];
                    double mx = (s.x + t.x) / 2, my = (s.y + t.y) / 2;
                    var inside = false;
                    for (var b = 0; b < polys.Count && !inside; b++)
                    {
                        if (b == a) continue;
                        var pb = polys[b];
                        for (var k = 0; k < pb.Length; k++)
                        {
                            var u = pb[k];
                            var w = pb[(k + 1) % pb.Length];
                            if (Polygons.DistanceToSegment(mx, my, u.x, u.y, w.x, w.y) < 1.3)
                            {
                                inside = true;
                                break;
                            }
                        }
                    }
                    if (!inside) result.Add((s, t));
                }
            }
            return result;
        }
    }
}
