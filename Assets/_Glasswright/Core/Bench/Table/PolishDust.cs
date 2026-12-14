using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D07 · o pó de giz que cobre o vitral depois da solda e o pano que o tira. HTML: gwPoPrepara (com gwDT e gwVN),
    /// estampa, escovar, reset e cantos. O pó é feito num raster a ,4 do tabuleiro: mais pó junto do chumbo, da borda
    /// da silhueta e dos pontos de solda (mais nas chaves sujas), com ruído; cada pixel reparte o pó em três camadas
    /// (até ,45, de ,45 a ,75 e acima de ,75). As camadas somam o pó em células de 22 px, e o pano tira de cada célula
    /// uma fração por camada a cada estampa. O progresso é o pó tirado sobre o total. As contas seguem os tipos do
    /// HTML: os Float32Array (pó das células, tabelas de exp, ruído) guardam em float, o resto em double.
    /// </summary>
    public sealed class PolishDust
    {
        /// <summary>A escala do raster sobre o tabuleiro (HTML: GS).</summary>
        public const double RasterScale = .4;

        /// <summary>O lado das células em px do tabuleiro (HTML: CS).</summary>
        public const int CellSize = 22;

        /// <summary>O raio do pano em px do tabuleiro (HTML: RAD, R02).</summary>
        public const double BrushRadius = 62;

        /// <summary>A distância entre duas estampas da passada (HTML: escovar, ceil(d/12)).</summary>
        public const double StampStep = 12;

        /// <summary>A distância do pano entre duas poeiras (HTML: acc ≥ 60).</summary>
        public const double DustEvery = 60;

        /// <summary>Quanto cada estampa tira de cada camada no miolo do pano (HTML: AL = GWPOAL || [,5; ,2; ,14]).</summary>
        public static readonly IReadOnlyList<double> LayerErase = new[] { .5, .2, .14 };

        /// <summary>O blur da silhueta em px do raster (HTML: filter blur(28·GS px)).</summary>
        internal const double BlurSigma = 28 * RasterScale;

        private const double Gs = RasterScale;
        private const int Cs = CellSize;
        private const double CornerLeftMax = .15;
        private const double CleanBelow = .6;
        private const int AlphaThreshold = 110;
        private const int TableSize = 512;
        private static readonly double2 LeadOffset = new double2(2, 3); // HTML: x.translate(2, 3) depois do scale(GS)

        private readonly float[] _a, _b, _c, _edge, _count;
        private readonly float[][] _left;
        private readonly int[] _corners;
        private readonly byte[] _color, _alphaA, _alphaB, _alphaC;
        private double _sum;
        private double _travel;

        /// <summary>O pó de giz do vitral na mesa, com os pontos da solda (local do tabuleiro).</summary>
        public PolishDust(StainedGlass glass, CutKind cut, IReadOnlyList<PolishPoint> points)
            : this(glass, cut, points, Rasterize(glass))
        {
        }

        private PolishDust(StainedGlass glass, CutKind cut, IReadOnlyList<PolishPoint> points, PolishMasks masks)
        {
            var s = TableBoardFit.For(glass).Scale;
            Width = glass.Width * s;
            Height = glass.Height * s;
            RasterWidth = RasterSide(Width);
            RasterHeight = RasterSide(Height);
            Columns = (int)math.ceil(Width / Cs);
            Rows = (int)math.ceil(Height / Cs);
            var cells = Columns * Rows;
            _a = new float[cells];
            _b = new float[cells];
            _c = new float[cells];
            _edge = new float[cells];
            _count = new float[cells];
            var n = RasterWidth * RasterHeight;
            _color = new byte[n * 3];
            _alphaA = new byte[n];
            _alphaB = new byte[n];
            _alphaC = new byte[n];
            Build(glass, cut, points, masks);

            _left = new[] { (float[])_a.Clone(), (float[])_b.Clone(), (float[])_c.Clone() };
            double total = 0;
            for (var i = 0; i < cells; i++) total += (double)_a[i] + _b[i] + _c[i];
            Total = math.max(1e-6, total);
            _sum = Total;

            var corners = new List<int>();
            double cornerTotal = 0;
            for (var i = 0; i < cells; i++)
            {
                if (_count[i] == 0 || !(_edge[i] / (double)_count[i] > .3)) continue;
                corners.Add(i);
                cornerTotal += (double)_a[i] + _b[i] + _c[i];
            }
            _corners = corners.ToArray();
            CornerTotal = cornerTotal;
        }

        /// <summary>O pó a partir das máscaras do canvas do HTML (testes: separa a conta do pó do raster).</summary>
        internal static PolishDust FromMasks(StainedGlass glass, CutKind cut, IReadOnlyList<PolishPoint> points,
            bool[] lead, bool[] outside, byte[] blur) =>
            new PolishDust(glass, cut, points, new PolishMasks(lead, outside, blur));

        /// <summary>A largura do vitral no tabuleiro, em px da mesa (HTML: W = v.W·s).</summary>
        public double Width { get; }

        /// <summary>A altura do vitral no tabuleiro, em px da mesa (HTML: H = v.H·s).</summary>
        public double Height { get; }

        /// <summary>A largura do raster (HTML: gw = max(8, round(W·GS))).</summary>
        public int RasterWidth { get; }

        /// <summary>A altura do raster (HTML: gh).</summary>
        public int RasterHeight { get; }

        /// <summary>As colunas de células (HTML: cols = ceil(W/CS)).</summary>
        public int Columns { get; }

        /// <summary>As linhas de células (HTML: rows).</summary>
        public int Rows { get; }

        /// <summary>O pó inicial somado de todas as células e camadas (HTML: S0).</summary>
        public double Total { get; }

        /// <summary>O pó inicial das células dos cantos (HTML: cantoS0).</summary>
        public double CornerTotal { get; }

        /// <summary>As células dos cantos: mais de ,3 do pó delas vem da borda da silhueta (HTML: canto).</summary>
        public IReadOnlyList<int> CornerCells => _corners;

        /// <summary>A parte do pó já tirada, de 0 a 1 (HTML: prog = 1 − S/S0).</summary>
        public double Progress => 1 - _sum / Total;

        /// <summary>Os cantos estão limpos: sobra no máximo ,15 do pó deles, ou não há cantos (HTML: cantos()).</summary>
        public bool CornersClean => _corners.Length == 0 || CornerTotal <= 0 || CornersLeft <= CornerLeftMax;

        /// <summary>A parte do pó dos cantos que sobra (HTML: _gwPo.cantosRem()).</summary>
        public double CornersLeft
        {
            get
            {
                if (CornerTotal == 0) return 0;
                double r = 0;
                foreach (var i in _corners) r += (double)_left[0][i] + _left[1][i] + _left[2][i];
                return r / CornerTotal;
            }
        }

        /// <summary>A cor do pó em cada pixel do raster, em RGB de 8 bits (HTML: d0/d1/d2, iguais nas três camadas).
        /// </summary>
        public IReadOnlyList<byte> Color => _color;

        /// <summary>O alfa de 8 bits de uma camada em cada pixel do raster, antes do pano (HTML: imgs[camada]).</summary>
        public IReadOnlyList<byte> LayerAlpha(int layer) => layer == 0 ? _alphaA : layer == 1 ? _alphaB : _alphaC;

        /// <summary>O pó inicial de uma camada numa célula (HTML: dA, dB, dC).</summary>
        public double InitialDust(int layer, int cell) => (layer == 0 ? _a : layer == 1 ? _b : _c)[cell];

        /// <summary>O pó que sobra numa camada de uma célula (HTML: rem).</summary>
        public double DustLeft(int layer, int cell) => _left[layer][cell];

        /// <summary>O pó que sobra numa camada, somado em todas as células.</summary>
        public double Left(int layer)
        {
            double t = 0;
            foreach (var x in _left[layer]) t += x;
            return t;
        }

        /// <summary>A parte da borda da silhueta no pó de uma célula, somada por pixel (HTML: cf).</summary>
        public double EdgeWeight(int cell) => _edge[cell];

        /// <summary>Os pixels do raster dentro da silhueta numa célula (HTML: ncell).</summary>
        public double PixelCount(int cell) => _count[cell];

        /// <summary>
        /// Passa o pano de <paramref name="from"/> a <paramref name="to"/> (px do tabuleiro): uma estampa a cada 12 px
        /// sem repetir a de saída; no pointerdown, os dois pontos são o mesmo e há uma estampa. HTML: escovar.
        /// </summary>
        /// <param name="lowPower">O baixo consumo, que tira a poeira (HTML: R.baixoConsumo).</param>
        public PolishStroke Brush(double2 from, double2 to, bool lowPower)
        {
            var d = SolderJoints.JsHypot(to.x - from.x, to.y - from.y);
            var n = (int)math.max(1, math.ceil(d / StampStep));
            var stamps = new double2[n];
            for (var k = 1; k <= n; k++)
            {
                var p = new double2(from.x + (to.x - from.x) * k / n, from.y + (to.y - from.y) * k / n);
                Stamp(p);
                stamps[k - 1] = p;
            }
            _travel += d;
            var dust = false;
            if (_travel >= DustEvery && !lowPower)
            {
                _travel = 0;
                dust = true;
            }
            var row = math.max(0, math.min(Rows - 1, (int)math.floor(to.y / Cs)));
            var col = math.max(0, math.min(Columns - 1, (int)math.floor(to.x / Cs)));
            var ci = row * Columns + col;
            var here = ((double)_left[0][ci] + _left[1][ci] + _left[2][ci]) / math.max(1, Cs * Cs * Gs * Gs);
            return new PolishStroke(Progress, math.max(0, math.min(1, 1 - here / CleanBelow)), stamps, dust);
        }

        /// <summary>
        /// Volta o pó ao começo. A distância andada para a poeira continua, como no HTML (reset não zera o acc).
        /// HTML: reset.
        /// </summary>
        public void Reset()
        {
            _a.CopyTo(_left[0], 0);
            _b.CopyTo(_left[1], 0);
            _c.CopyTo(_left[2], 0);
            _sum = Total;
        }

        // HTML: estampa, o pano tira AL·w de cada camada das células a até 62 px, com w = 1 até ,25 do raio e caindo
        // em linha até 0 no raio, pela distância do centro da célula.
        private void Stamp(double2 p)
        {
            int c0 = math.max(0, (int)math.floor((p.x - BrushRadius) / Cs)),
                c1 = math.min(Columns - 1, (int)math.floor((p.x + BrushRadius) / Cs)),
                r0 = math.max(0, (int)math.floor((p.y - BrushRadius) / Cs)),
                r1 = math.min(Rows - 1, (int)math.floor((p.y + BrushRadius) / Cs));
            for (var r = r0; r <= r1; r++)
                for (var c = c0; c <= c1; c++)
                {
                    var w = Weight(SolderJoints.JsHypot((c + .5) * Cs - p.x, (r + .5) * Cs - p.y));
                    if (w <= 0) continue;
                    var i = r * Columns + c;
                    for (var li = 0; li < 3; li++)
                    {
                        double o = _left[li][i], next = o * (1 - LayerErase[li] * w);
                        _sum += next - o;
                        _left[li][i] = (float)next;
                    }
                }
        }

        private static double Weight(double d) =>
            d >= BrushRadius ? 0 : d <= BrushRadius * .25 ? 1 : 1 - (d - BrushRadius * .25) / (BrushRadius * .75);

        private static int RasterSide(double size) => math.max(8, (int)math.floor(size * Gs + .5));

        private void Build(StainedGlass glass, CutKind cut, IReadOnlyList<PolishPoint> points, PolishMasks masks)
        {
            int gw = RasterWidth, gh = RasterHeight, n = gw * gh;
            var dL = DistanceTransform(masks.Lead, gw, gh);
            var outside = masks.Outside;
            var dE = DistanceTransform(outside, gw, gh);

            // HTML: wl, o pó a mais em volta dos pontos de solda (gaussiana de raio 44 + 11·suj nas chaves, 30 no resto).
            var wl = new float[n];
            foreach (var p in points)
            {
                var sj = math.min(3, p.Dirt);
                double cx = p.Position.x * Gs, cy = p.Position.y * Gs;
                var r = (p.IsKey ? 44 + 11 * sj : 30) * Gs;
                var am = p.IsKey ? .8 + .1 * sj + (p.Good ? .08 : 0) : .5;
                int x0 = math.max(0, (int)math.floor(cx - r * 1.6)), x1 = math.min(gw - 1, (int)math.ceil(cx + r * 1.6)),
                    y0 = math.max(0, (int)math.floor(cy - r * 1.6)), y1 = math.min(gh - 1, (int)math.ceil(cy + r * 1.6));
                for (var y = y0; y <= y1; y++)
                    for (var x = x0; x <= x1; x++)
                    {
                        var q = ((x - cx) * (x - cx) + (y - cy) * (y - cy)) / (r * r);
                        wl[y * gw + x] = (float)math.min(1.1, wl[y * gw + x] + am * math.exp(-q));
                    }
            }

            var rng = new CutRandom(CutHash.Fnv1a("po:" + glass.Id + ":" + cut.HtmlId() + ":" + gw + "x" + gh));
            var n1 = new ValueNoise(rng, (int)math.ceil(gw / 45.0), (int)math.ceil(gh / 45.0));
            var n2 = new ValueNoise(rng, (int)math.ceil(gw / 15.0), (int)math.ceil(gh / 15.0));
            var rb = new float[gh];
            for (var y = 0; y < gh; y++) rb[y] = (float)(.8 + .3 * rng.Next());
            for (var y = 1; y < gh - 1; y++) rb[y] = (float)((rb[y - 1] + rb[y] * 2.0 + rb[y + 1]) / 4);

            float[] lj = new float[TableSize], le1 = new float[TableSize], le2 = new float[TableSize], le3 = new float[TableSize];
            for (var k = 0; k < TableSize; k++)
            {
                var g = k / 4.0;
                lj[k] = (float)math.exp(-g / (8 * Gs));
                le1[k] = (float)math.exp(-g / (18 * Gs));
                le2[k] = (float)math.exp(-g / (40 * Gs));
                le3[k] = (float)math.exp(-g / (60 * Gs));
            }

            var solder = points.Count > 0;
            for (var y = 0; y < gh; y++)
            {
                double rby = rb[y];
                var cr = math.min(Rows - 1, (int)math.floor(y / Gs / Cs)) * Columns;
                for (var x = 0; x < gw; x++)
                {
                    var i = y * gw + x;
                    if (outside[i]) continue;
                    int kL = math.min(TableSize - 1, (int)(dL[i] * 4.0)), kE = math.min(TableSize - 1, (int)(dE[i] * 4.0));
                    var f2 = masks.Blur[i] / 255.0;
                    var cn = math.clamp((.5 - f2) * 4, 0, 1);
                    var nz = (.65 * n1.At(x / 45.0, y / 45.0) + .35 * n2.At(x / 15.0, y / 15.0) - .5) * .8;
                    var edge = .6 * le1[kE] + .4 * le2[kE];
                    var d = (.02 + (solder ? .4 : .95) * lj[kL] + wl[i] + (solder ? .32 : .55) * edge
                             + .12 * cn * le3[kE] + nz * (solder ? .75 : 1)) * rby;
                    d = d < 0 ? 0 : d > 1.1 ? 1.1 : d;
                    var a = d < .45 ? d : .45;
                    var b = math.clamp(d - .45, 0, .30);
                    var c = math.max(0, d - .75);

                    var k = math.clamp((d - .55) / .35, 0, 1);
                    k = k * k * (3 - 2 * k);
                    _color[i * 3] = Uint8Clamp(234 - 49 * k);
                    _color[i * 3 + 1] = Uint8Clamp(229 - 53 * k);
                    _color[i * 3 + 2] = Uint8Clamp(219 - 57 * k);
                    _alphaA[i] = Uint8Clamp(a * 247);
                    _alphaB[i] = Uint8Clamp(b * 247);
                    _alphaC[i] = Uint8Clamp(c * 247);

                    var ci = cr + math.min(Columns - 1, (int)math.floor(x / Gs / Cs));
                    _a[ci] = (float)(_a[ci] + a);
                    _b[ci] = (float)(_b[ci] + b);
                    _c[ci] = (float)(_c[ci] + c);
                    _edge[ci] = (float)(_edge[ci] + (.55 * edge + .12 * cn * le3[kE]));
                    _count[ci]++;
                }
            }
        }

        // O Uint8ClampedArray do JS: prende a [0, 255] e arredonda o meio para o par (ToUint8Clamp), não como o
        // Math.round.
        private static byte Uint8Clamp(double v)
        {
            if (!(v > 0)) return 0;
            if (v >= 255) return 255;
            var f = math.floor(v);
            if (f + .5 < v) return (byte)(f + 1);
            if (v < f + .5) return (byte)f;
            return (byte)(f % 2 == 0 ? f : f + 1);
        }

        /// <summary>
        /// A distância de chanfro 3-4 até a máscara, dividida por 3, em float. HTML: gwDT.
        /// </summary>
        internal static float[] DistanceTransform(bool[] mask, int w, int h)
        {
            var d = new float[w * h];
            const float inf = 1e7f;
            for (var i = 0; i < d.Length; i++) d[i] = mask[i] ? 0 : inf;
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var i = y * w + x;
                    var v = d[i];
                    if (x > 0) v = math.min(v, d[i - 1] + 3);
                    if (y > 0)
                    {
                        v = math.min(v, d[i - w] + 3);
                        if (x > 0) v = math.min(v, d[i - w - 1] + 4);
                        if (x < w - 1) v = math.min(v, d[i - w + 1] + 4);
                    }
                    d[i] = v;
                }
            for (var y = h - 1; y >= 0; y--)
                for (var x = w - 1; x >= 0; x--)
                {
                    var i = y * w + x;
                    var v = d[i];
                    if (x < w - 1) v = math.min(v, d[i + 1] + 3);
                    if (y < h - 1)
                    {
                        v = math.min(v, d[i + w] + 3);
                        if (x < w - 1) v = math.min(v, d[i + w + 1] + 4);
                        if (x > 0) v = math.min(v, d[i + w - 1] + 4);
                    }
                    d[i] = v;
                }
            for (var i = 0; i < d.Length; i++) d[i] = (float)(d[i] / 3.0);
            return d;
        }

        /// <summary>
        /// As máscaras do raster feitas no Core, no lugar dos canvas do HTML: o traço do chumbo (largura
        /// max(4, chumbo·s), junções redondas, deslocado (2, 3) px do tabuleiro), o preenchimento da silhueta e o blur
        /// dela. A cobertura de cada pixel é a do pixel de lado 1 na direção da borda mais perto (exata para bordas
        /// retas), e o pixel entra na máscara com o alfa acima de 110, como no HTML; o blur é gaussiano com σ = 11,2 px
        /// sobre a cobertura em 8 bits, no lugar das caixas do Skia. HTML: raster, lead, inside, blurC.
        /// </summary>
        internal static PolishMasks Rasterize(StainedGlass glass)
        {
            var s = TableBoardFit.For(glass).Scale;
            int gw = RasterSide(glass.Width * s), gh = RasterSide(glass.Height * s), n = gw * gh;
            var leadWidth = math.max(4, (glass.LeadWidth > 0 ? glass.LeadWidth : 6) * s);

            // Chumbo: a menor distância de cada pixel aos lados das regiões (caminhos fechados).
            var hw = leadWidth * Gs / 2;
            var leadDist = new double[n];
            for (var i = 0; i < n; i++) leadDist[i] = double.PositiveInfinity;
            foreach (var region in glass.Regions)
            {
                var pts = region.Points;
                for (int k = 0, m = pts.Length; k < m; k++)
                {
                    var a = (pts[k] * s + LeadOffset) * Gs;
                    var b = (pts[(k + 1) % m] * s + LeadOffset) * Gs;
                    SegmentDistance(leadDist, gw, gh, a, b, hw + 1);
                }
            }
            var lead = new bool[n];
            for (var i = 0; i < n; i++)
                lead[i] = Alpha8(BandCoverage(leadDist[i], hw)) > AlphaThreshold;

            // Silhueta: dentro pela regra par-ímpar e a distância à borda para a cobertura.
            var sil = new double2[glass.Silhouette.Length];
            for (var k = 0; k < sil.Length; k++) sil[k] = glass.Silhouette[k] * s * Gs;
            var edgeDist = new double[n];
            for (var i = 0; i < n; i++) edgeDist[i] = double.PositiveInfinity;
            for (int k = 0, m = sil.Length; k < m; k++) SegmentDistance(edgeDist, gw, gh, sil[k], sil[(k + 1) % m], 2);
            var outside = new bool[n];
            var fill = new double[n];
            for (var y = 0; y < gh; y++)
                for (var x = 0; x < gw; x++)
                {
                    var i = y * gw + x;
                    var inside = Polygons.Contains(sil, x + .5, y + .5);
                    var sd = math.min(edgeDist[i], 1) * (inside ? 1 : -1);
                    var alpha = Alpha8(math.clamp(sd + .5, 0, 1));
                    fill[i] = alpha / 255.0;
                    outside[i] = alpha <= AlphaThreshold;
                }

            return new PolishMasks(lead, outside, Blur(fill, gw, gh, BlurSigma));
        }

        private static int Alpha8(double coverage) => (int)math.floor(coverage * 255 + .5);

        // A parte do pixel de lado 1, centrado a dist da linha, coberta por uma faixa de meia largura hw.
        private static double BandCoverage(double dist, double hw) =>
            math.max(0, math.min(dist + .5, hw) - math.max(dist - .5, -hw));

        // Menor distância do centro de cada pixel ao segmento, só na caixa do segmento com a folga dada.
        private static void SegmentDistance(double[] dist, int w, int h, double2 a, double2 b, double reach)
        {
            int x0 = math.max(0, (int)math.floor(math.min(a.x, b.x) - reach)),
                x1 = math.min(w - 1, (int)math.ceil(math.max(a.x, b.x) + reach)),
                y0 = math.max(0, (int)math.floor(math.min(a.y, b.y) - reach)),
                y1 = math.min(h - 1, (int)math.ceil(math.max(a.y, b.y) + reach));
            var ab = b - a;
            var len2 = math.dot(ab, ab);
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    var p = new double2(x + .5, y + .5);
                    var t = len2 > 0 ? math.clamp(math.dot(p - a, ab) / len2, 0, 1) : 0;
                    var d = math.length(p - (a + ab * t));
                    var i = y * w + x;
                    if (d < dist[i]) dist[i] = d;
                }
        }

        // Blur gaussiano separável, com zero fora do raster, devolvido em alfa de 8 bits.
        private static byte[] Blur(double[] src, int w, int h, double sigma)
        {
            var radius = (int)math.ceil(sigma * 3);
            var kernel = new double[radius * 2 + 1];
            double sum = 0;
            for (var k = -radius; k <= radius; k++) sum += kernel[k + radius] = math.exp(-k * k / (2 * sigma * sigma));
            for (var k = 0; k < kernel.Length; k++) kernel[k] /= sum;
            var tmp = new double[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    double v = 0;
                    for (var k = -radius; k <= radius; k++)
                    {
                        var xx = x + k;
                        if (xx >= 0 && xx < w) v += src[y * w + xx] * kernel[k + radius];
                    }
                    tmp[y * w + x] = v;
                }
            var result = new byte[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    double v = 0;
                    for (var k = -radius; k <= radius; k++)
                    {
                        var yy = y + k;
                        if (yy >= 0 && yy < h) v += tmp[yy * w + x] * kernel[k + radius];
                    }
                    result[y * w + x] = (byte)math.clamp(Alpha8(v), 0, 255);
                }
            return result;
        }
    }
}
