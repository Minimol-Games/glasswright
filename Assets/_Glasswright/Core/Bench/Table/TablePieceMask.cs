using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · a máscara de uma peça solta em células de <c>cell</c> px da mesa, girada e virada como está (HTML:
    /// _mascara(peça, o)): o HTML desenha a peça num canvas de 1/o da escala e guarda as células com alfa > 40. Aqui a
    /// cobertura do vidro é a área exata do polígono em cada célula, e o traço do chumbo segue a rampa de borda do canvas
    /// (alfa = cobertura · 255). O antisserrilhado do navegador não se reproduz célula a célula: ~1–2% das células da
    /// borda divergem (Docs/desvios.md, D04). As células são relativas ao centro da peça; a grade começa na fração de
    /// <c>caixa.x / o</c>, como o canvas.
    /// </summary>
    public static class TablePieceMask
    {
        private const double AlphaThreshold = 40; // HTML: d[…·4 + 3] > 40

        /// <summary>As células (x, y) cobertas pela peça, relativas a round(centro / cell) (HTML: _mascara).</summary>
        public static List<int2> Cells(TablePiece piece, double boardScale, double cell)
        {
            var shape = piece.Shape;
            // HTML: caixaPeca(a, 0, 0, 1) usa a escala vista (escalaVis); o desenho, não.
            var box = TableScatter.PieceBox(piece, boardScale * piece.ShownScale, double2.zero);
            int w = (int)math.ceil(box.z / cell) + 2, h = (int)math.ceil(box.w / cell) + 2;
            // HTML: translate(−s.x/o + 1, −s.y/o + 1), scale(r/o), rotate(rot·π/2), [scale(−1, 1)], translate(−cx, −cy)
            var t = new double2(-box.x / cell + 1, -box.y / cell + 1);
            int ox = (int)math.floor(box.x / cell) - 1, oy = (int)math.floor(box.y / cell) - 1;
            var angle = piece.Rotation * math.PI_DBL / 2;
            double cos = math.cos(angle), sin = math.sin(angle);
            var k = boardScale / cell;
            double2 ToCanvas(double2 p)
            {
                var v = p - shape.Center;
                if (piece.Back) v.x = -v.x;
                return t + new double2(v.x * cos - v.y * sin, v.x * sin + v.y * cos) * k;
            }

            var coverage = new double[w * h];
            if (shape.IsLead)
            {
                // HTML: lineWidth = max(largura_chumbo·2, o/r·1,2) no desenho; pontas retas, juntas redondas.
                var half = math.max(shape.LeadWidth * 2, cell / boardScale * 1.2) / 2 * k;
                var lines = new List<double2[]>();
                foreach (var line in shape.Paths) lines.Add(line.Select(ToCanvas).ToArray());
                StrokeCoverage(lines, half, w, h, coverage);
            }
            else
                foreach (var poly in shape.Paths)
                    FillCoverage(poly.Select(ToCanvas).ToArray(), w, h, coverage);

            var cells = new List<int2>();
            for (var py = 0; py < h; py++)
            for (var px = 0; px < w; px++)
                if (math.min(1, coverage[py * w + px]) * 255 > AlphaThreshold + .5)
                    cells.Add(new int2(px + ox, py + oy));
            return cells;
        }

        // Área exata do polígono em cada pixel: recorte pelo quadrado do pixel (Sutherland–Hodgman serve para
        // polígonos côncavos quando só a área importa).
        private static void FillCoverage(double2[] poly, int w, int h, double[] coverage)
        {
            double x0 = double.PositiveInfinity, y0 = double.PositiveInfinity;
            double x1 = double.NegativeInfinity, y1 = double.NegativeInfinity;
            foreach (var p in poly)
            {
                x0 = math.min(x0, p.x);
                y0 = math.min(y0, p.y);
                x1 = math.max(x1, p.x);
                y1 = math.max(y1, p.y);
            }

            var a = new List<double2>(poly.Length + 8);
            var b = new List<double2>(poly.Length + 8);
            for (var py = math.max(0, (int)math.floor(y0)); py < math.min(h, (int)math.ceil(y1)); py++)
            {
                // Recorta a faixa da linha uma vez e depois cada pixel dela.
                a.Clear();
                a.AddRange(poly);
                Clip(a, b, 1, -py);
                Clip(a, b, 1, py + 1, true);
                if (a.Count < 3) continue;
                var row = a.ToArray();
                for (var px = math.max(0, (int)math.floor(x0)); px < math.min(w, (int)math.ceil(x1)); px++)
                {
                    a.Clear();
                    a.AddRange(row);
                    Clip(a, b, 0, -px);
                    Clip(a, b, 0, px + 1, true);
                    if (a.Count >= 3) coverage[py * w + px] += math.abs(Area(a));
                }
            }
        }

        /// <summary>Mantém o lado coord ≥ −limit (ou coord ≤ limit, com <paramref name="below"/>) do eixo 0 (x) ou 1 (y).</summary>
        private static void Clip(List<double2> poly, List<double2> tmp, int axis, double limit, bool below = false)
        {
            tmp.Clear();
            double Side(double2 p) => below ? limit - p[axis] : p[axis] + limit;
            for (var i = 0; i < poly.Count; i++)
            {
                double2 cur = poly[i], next = poly[(i + 1) % poly.Count];
                double sc = Side(cur), sn = Side(next);
                if (sc >= 0) tmp.Add(cur);
                if (sc >= 0 != sn >= 0) tmp.Add(cur + (next - cur) * (sc / (sc - sn)));
            }

            poly.Clear();
            poly.AddRange(tmp);
        }

        private static double Area(List<double2> poly)
        {
            double s = 0;
            for (var i = 0; i < poly.Count; i++)
            {
                double2 p = poly[i], q = poly[(i + 1) % poly.Count];
                s += p.x * q.y - q.x * p.y;
            }

            return s / 2;
        }

        // O traço do chumbo tem ~1,5 px de canvas: a área exata fica fina demais. O canvas do navegador põe na borda uma
        // rampa de 1 px (cobertura = 0,5 + distância para dentro), então o pixel passa do limiar quando o centro fica a
        // menos de 0,5 − 40,5/255 px do traço: o traço alargado por essa folga, com as pontas retas também alongadas.
        private static void StrokeCoverage(List<double2[]> lines, double half, int w, int h, double[] coverage)
        {
            const double ramp = .5 - (AlphaThreshold + .5) / 255;
            for (var py = 0; py < h; py++)
            for (var px = 0; px < w; px++)
                if (NearStroke(lines, new double2(px + .5, py + .5), half + ramp, ramp))
                    coverage[py * w + px] = 1;
        }

        // Traço com pontas retas (lineCap butt, alongadas <paramref name="capGrow"/>) e juntas redondas (lineJoin round).
        private static bool NearStroke(List<double2[]> lines, double2 p, double half, double capGrow)
        {
            foreach (var line in lines)
                for (var n = 1; n < line.Length; n++)
                {
                    double2 a = line[n - 1], b = line[n], ab = b - a;
                    var len = math.length(ab);
                    if (len > 0)
                    {
                        var u = ab / len;
                        var t = math.dot(p - a, u);
                        double t0 = n == 1 ? -capGrow : 0, t1 = n == line.Length - 1 ? len + capGrow : len;
                        if (t >= t0 && t <= t1 && math.abs((p - a).x * u.y - (p - a).y * u.x) <= half) return true;
                    }

                    if (n < line.Length - 1 && math.distance(p, b) <= half) return true;
                }

            return false;
        }
    }
}
