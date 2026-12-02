using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// Rasterizador por área de cobertura que imita o canvas 2D do HTML (qa): o desenho escalado por
    /// <c>scale</c>, deslocado 2 px, num canvas de <c>width</c> × <c>height</c>. Cada pixel recebe a fração exata da sua
    /// área coberta pelo polígono (acumulação de área por aresta), convertida para alfa de 8 bits com os limiares de
    /// opaco e vazio do Chrome. O resultado bate com o canvas do Chrome no miolo das formas; na beira de cada forma
    /// um pixel pode cair de um lado ou do outro (desvio D12 em Docs/desvios.md).
    /// </summary>
    internal sealed class CutRaster
    {
        private const double Offset = 2;
        private const int StrokeSamples = 4;

        private readonly int _width;
        private readonly int _height;
        private readonly double _scale;

        public CutRaster(int width, int height, double scale)
        {
            _width = width;
            _height = height;
            _scale = scale;
        }

        /// <summary>
        /// Pinta as formas em ordem, cada uma com uma cor só, e lê de volta qual forma ocupa cada pixel por inteiro:
        /// 1 + índice da forma, ou 0 quando o pixel está vazio, pela metade ou misturado com outra forma. Corresponde ao
        /// canvas de cores do HTML lido com alfa 255 e cor exata (qa, s e b).
        /// </summary>
        public int[] Labels(IEnumerable<IReadOnlyList<double2[]>> shapes)
        {
            var label = new int[_width * _height];
            var k = 0;
            foreach (var shape in shapes)
            {
                k++;
                var cov = Fill(shape, out var bx, out var by, out var bw, out var bh);
                for (var y = 0; y < bh; y++)
                    for (var x = 0; x < bw; x++)
                    {
                        var a = Alpha8(cov[y * bw + x]);
                        if (a == 0) continue;
                        int px = bx + x, py = by + y;
                        if (px < 0 || py < 0 || px >= _width || py >= _height) continue;
                        // Opaco por inteiro: a forma cobre o que havia. Parcial: o pixel fica translúcido ou misturado.
                        label[py * _width + px] = a == 255 ? k : 0;
                    }
            }
            return label;
        }

        /// <summary>
        /// Alfa (0–255) de cada pixel com os polígonos preenchidos e os traços desenhados por cima, em branco, com
        /// pontas e junções redondas e espessura max(2, 1,5·w). Corresponde ao canvas de detalhe do HTML (qa, m).
        /// </summary>
        public int[] Alpha(IEnumerable<double2[]> fills, IEnumerable<PaintStroke> strokes)
        {
            var alpha = new double[_width * _height];
            foreach (var poly in fills)
            {
                var cov = Fill(new[] { poly }, out var bx, out var by, out var bw, out var bh);
                Composite(alpha, cov, bx, by, bw, bh);
            }
            if (strokes != null)
                foreach (var stroke in strokes)
                {
                    var cov = Stroke(stroke, out var bx, out var by, out var bw, out var bh);
                    Composite(alpha, cov, bx, by, bw, bh);
                }
            var result = new int[alpha.Length];
            for (var i = 0; i < alpha.Length; i++) result[i] = (int)math.floor(alpha[i] * 255 + 0.5);
            return result;
        }

        /// <summary>
        /// Cobertura a partir da qual o pixel fica opaco, e abaixo da qual fica vazio. O antisserrilhado do Chrome não é
        /// a área exata: ele arredonda para opaco um pixel quase coberto e descarta lascas finas. Os dois limiares
        /// foram ajustados contra o canvas do Chrome (menos pixels diferentes em 5 mesas de referência).
        /// </summary>
        private const double FullAt = 252.0 / 255, EmptyAt = 1.5 / 255;

        /// <summary>Cobertura para alfa de 8 bits, com os limiares de opaco e vazio do Chrome.</summary>
        private static int Alpha8(double coverage) =>
            coverage >= FullAt ? 255 : coverage < EmptyAt ? 0 : (int)math.floor(coverage * 255 + 0.5);

        /// <summary>Compõe uma camada sobre o alfa acumulado (source-over).</summary>
        private void Composite(double[] alpha, double[] cov, int bx, int by, int bw, int bh)
        {
            for (var y = 0; y < bh; y++)
                for (var x = 0; x < bw; x++)
                {
                    var a = Alpha8(cov[y * bw + x]) / 255.0;
                    if (a == 0) continue;
                    int px = bx + x, py = by + y;
                    if (px < 0 || py < 0 || px >= _width || py >= _height) continue;
                    var i = py * _width + px;
                    alpha[i] = a + alpha[i] * (1 - a);
                }
        }

        /// <summary>
        /// Cobertura de cada pixel da caixa da forma (regra nonzero aproximada pelo valor absoluto da soma), pelo
        /// método de acumulação de área por aresta.
        /// </summary>
        private double[] Fill(IReadOnlyList<double2[]> polys, out int bx, out int by, out int bw, out int bh)
        {
            double minX = double.PositiveInfinity, minY = double.PositiveInfinity, maxX = double.NegativeInfinity, maxY = double.NegativeInfinity;
            foreach (var poly in polys)
                foreach (var p in poly)
                {
                    double x = Offset + p.x * _scale, y = Offset + p.y * _scale;
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            if (double.IsInfinity(minX))
            {
                bx = by = bw = bh = 0;
                return new double[0];
            }
            bx = (int)math.floor(minX) - 1;
            by = (int)math.floor(minY);
            bw = (int)math.ceil(maxX) - bx + 3;
            bh = math.max(1, (int)math.ceil(maxY) - by);
            var acc = new double[bw * bh];
            foreach (var poly in polys)
                for (int i = 0, n = poly.Length; i < n; i++)
                {
                    var a = poly[i];
                    var b = poly[(i + 1) % n];
                    Line(acc, bw, bh,
                        Offset + a.x * _scale - bx, Offset + a.y * _scale - by,
                        Offset + b.x * _scale - bx, Offset + b.y * _scale - by);
                }
            for (var y = 0; y < bh; y++)
            {
                var sum = 0.0;
                for (var x = 0; x < bw; x++)
                {
                    var i = y * bw + x;
                    sum += acc[i];
                    acc[i] = math.min(1, math.abs(sum));
                }
            }
            return acc;
        }

        /// <summary>
        /// Acumula a área com sinal que a aresta (x0, y0)–(x1, y1) deixa à sua direita em cada célula da linha, em
        /// coordenadas da caixa. A soma corrida de cada linha dá a cobertura (o método do font-rs).
        /// </summary>
        private static void Line(double[] acc, int w, int h, double x0, double y0, double x1, double y1)
        {
            if (y0 == y1) return;
            double dir;
            if (y0 < y1) dir = 1;
            else
            {
                dir = -1;
                (x0, x1) = (x1, x0);
                (y0, y1) = (y1, y0);
            }
            var dxdy = (x1 - x0) / (y1 - y0);
            var x = x0;
            var ys = (int)math.max(0, math.floor(y0));
            if (y0 < 0) x -= y0 * dxdy;
            var ye = math.min(h, (int)math.ceil(y1));
            for (var y = ys; y < ye; y++)
            {
                var row = y * w;
                var dy = math.min(y + 1, y1) - math.max(y, y0);
                var xnext = x + dxdy * dy;
                var d = dy * dir;
                double xa = x < xnext ? x : xnext, xb = x < xnext ? xnext : x;
                var xaf = math.floor(xa);
                var xai = (int)xaf;
                var xbc = math.ceil(xb);
                var xbi = (int)xbc;
                if (xbi <= xai + 1)
                {
                    var xmf = 0.5 * (x + xnext) - xaf;
                    acc[row + xai] += d - d * xmf;
                    acc[row + xai + 1] += d * xmf;
                }
                else
                {
                    var s = 1 / (xb - xa);
                    var x0f = xa - xaf;
                    var a0 = 0.5 * s * (1 - x0f) * (1 - x0f);
                    var x1f = xb - xbc + 1;
                    var am = 0.5 * s * x1f * x1f;
                    acc[row + xai] += d * a0;
                    if (xbi == xai + 2) acc[row + xai + 1] += d * (1 - a0 - am);
                    else
                    {
                        var a1 = s * (1.5 - x0f);
                        acc[row + xai + 1] += d * (a1 - a0);
                        for (var xi = xai + 2; xi < xbi - 1; xi++) acc[row + xi] += d * s;
                        var a2 = a1 + (xbi - xai - 3) * s;
                        acc[row + xbi - 1] += d * (1 - a2 - am);
                    }
                    acc[row + xbi] += d * am;
                }
                x = xnext;
            }
        }

        /// <summary>
        /// Cobertura de um traço com pontas e junções redondas, por amostragem 4×4 em cada pixel (pixel coberto pela
        /// fração das amostras a até meia espessura da polilinha).
        /// </summary>
        private double[] Stroke(PaintStroke stroke, out int bx, out int by, out int bw, out int bh)
        {
            var hw = math.max(2, stroke.Width * 1.5) * _scale / 2;
            var pts = new double2[stroke.Points.Length];
            double minX = double.PositiveInfinity, minY = double.PositiveInfinity, maxX = double.NegativeInfinity, maxY = double.NegativeInfinity;
            for (var i = 0; i < pts.Length; i++)
            {
                pts[i] = new double2(Offset + stroke.Points[i].x * _scale, Offset + stroke.Points[i].y * _scale);
                minX = math.min(minX, pts[i].x);
                minY = math.min(minY, pts[i].y);
                maxX = math.max(maxX, pts[i].x);
                maxY = math.max(maxY, pts[i].y);
            }
            if (pts.Length == 0)
            {
                bx = by = bw = bh = 0;
                return new double[0];
            }
            bx = (int)math.floor(minX - hw) - 1;
            by = (int)math.floor(minY - hw) - 1;
            bw = (int)math.ceil(maxX + hw) - bx + 2;
            bh = (int)math.ceil(maxY + hw) - by + 2;
            var cov = new double[bw * bh];
            const double inv = 1.0 / (StrokeSamples * StrokeSamples);
            for (var y = 0; y < bh; y++)
                for (var x = 0; x < bw; x++)
                {
                    var hits = 0;
                    for (var sy = 0; sy < StrokeSamples; sy++)
                        for (var sx = 0; sx < StrokeSamples; sx++)
                        {
                            double px = bx + x + (sx + 0.5) / StrokeSamples, py = by + y + (sy + 0.5) / StrokeSamples;
                            for (var i = 0; i < pts.Length; i++)
                            {
                                var a = pts[i];
                                var b = pts[i + 1 < pts.Length ? i + 1 : i];
                                if (Polygons.DistanceToSegment(px, py, a.x, a.y, b.x, b.y) <= hw) { hits++; break; }
                            }
                        }
                    cov[y * bw + x] = hits * inv;
                }
            return cov;
        }
    }
}
