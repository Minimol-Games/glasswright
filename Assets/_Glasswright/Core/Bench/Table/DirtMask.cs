using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D03 · a sujeira de uma peça: uma grade de 32 × 32 células sobre a caixa da peça (com folga), cada uma com a
    /// sujeira de 0 a 255, o úmido do pano e o brilho de quando a célula fica limpa. HTML: e0 (sem o desenho, que fica
    /// na apresentação), com a carga inicial de gwCargaMascara. O úmido e o brilho são float32, como os Float32Array
    /// do HTML.
    /// </summary>
    public sealed class DirtMask
    {
        /// <summary>Células por lado (HTML: S2).</summary>
        public const int Side = 32;

        /// <summary>Células da grade.</summary>
        public const int Cells = Side * Side;

        private const int LiveThreshold = 70; // HTML: e0, célula acima de 70 que cai a 70 ou menos acende (vivo = 1)

        private readonly bool[] _inside;
        private readonly byte[] _dirt = new byte[Cells];
        private readonly float[] _wet = new float[Cells];
        private readonly float[] _live = new float[Cells];

        /// <param name="inside">As células dentro da peça, linha a linha (HTML: dentro, de h9); nenhuma dentro vale a
        /// grade inteira, como o h9.</param>
        /// <param name="seed">A semente da carga (HTML: Q1(peça.id) ^ semente, ver <see cref="SeedFor"/>).</param>
        /// <param name="kind">O tipo de sujeira (HTML: tipo).</param>
        /// <param name="clean">Já começa limpa, sem carga (HTML: t).</param>
        /// <param name="box">A caixa da peça que a grade cobre, em px do desenho: x, y, largura e altura (HTML: bb).
        /// </param>
        public DirtMask(IReadOnlyList<bool> inside, uint seed, DirtKind kind, bool clean = false, double4 box = default)
        {
            Box = box;
            _inside = new bool[Cells];
            var count = 0;
            for (var i = 0; i < Cells; i++)
                if (_inside[i] = inside[i]) count++;
            if (count == 0)
            {
                // HTML: h9, r === 0 && o.fill(1).
                for (var i = 0; i < Cells; i++) _inside[i] = true;
                count = Cells;
            }
            InsideCount = count;
            Kind = kind;
            Clean = clean;
            if (!clean) Load(new CutRandom(seed));
        }

        /// <summary>O tipo de sujeira (HTML: tipo).</summary>
        public DirtKind Kind { get; }

        /// <summary>A caixa da peça que a grade cobre, em px do desenho: x, y, largura e altura (HTML: peca.bb).</summary>
        public double4 Box { get; }

        /// <summary>As células dentro da peça (HTML: dentro).</summary>
        public IReadOnlyList<bool> Inside => _inside;

        /// <summary>Quantas células ficam dentro da peça (HTML: nDentro).</summary>
        public int InsideCount { get; }

        /// <summary>A sujeira de cada célula, 0 a 255 (HTML: m).</summary>
        public IReadOnlyList<byte> Dirt => _dirt;

        /// <summary>O úmido do pano em cada célula, 0 a 1, que seca em ,5 s (HTML: umido).</summary>
        public IReadOnlyList<float> Wet => _wet;

        /// <summary>O brilho da célula que acabou de ficar limpa, 0 a 1, que some em 1,2 s (HTML: vivo).</summary>
        public IReadOnlyList<float> Live => _live;

        /// <summary>Limpa de vez (HTML: limpa): só pelo <see cref="CleanAll"/> ou nascida limpa.</summary>
        public bool Clean { get; private set; }

        /// <summary>Úmido ou brilho ainda mudando: o <see cref="Update"/> tem o que fazer (HTML: ativo).</summary>
        public bool Active { get; private set; }

        /// <summary>Muda sempre que o desenho da sujeira precisa ser refeito (HTML: mudou = true).</summary>
        public int Version { get; private set; }

        /// <summary>A semente da carga da peça <paramref name="pieceId"/> (HTML: Q1(d.id) ^ semente).</summary>
        public static uint SeedFor(string pieceId, uint seed) => CutHash.Fnv1a(pieceId) ^ seed;

        /// <summary>
        /// As células da grade dentro da peça: o centro de cada célula na caixa <paramref name="box"/> (x, y, largura,
        /// altura, em px do desenho) passa no teste <paramref name="contains"/>. HTML: h9 com a caixa bb e $5.
        /// </summary>
        public static bool[] InsideFor(double4 box, System.Func<double2, bool> contains)
        {
            var cells = new bool[Cells];
            for (var s = 0; s < Side; s++)
                for (var i = 0; i < Side; i++)
                    cells[s * Side + i] = contains(new double2(box.x + (i + .5) / Side * box.z,
                        box.y + (s + .5) / Side * box.w));
            return cells;
        }

        /// <summary>Quanto da peça já está limpo, 0 a 1 (HTML: fracaoLimpa).</summary>
        public double CleanFraction()
        {
            double sum = 0;
            for (var o = 0; o < Cells; o++)
                if (_inside[o]) sum += _dirt[o];
            return 1 - sum / (255.0 * InsideCount);
        }

        /// <summary>
        /// Passa o pano numa elipse com centro (<paramref name="u"/>, <paramref name="v"/>) e raios
        /// (<paramref name="ru"/>, <paramref name="rv"/>), em frações da caixa: tira de cada célula
        /// ceil(sujeira · força · k), com k = 1 − distância², e molha a célula; com movimento
        /// (<paramref name="dx"/>, <paramref name="dy"/>), parte da sujeira tirada (18%) é empurrada para a célula à
        /// frente. Devolve se tirou alguma sujeira. HTML: e0.esfregar.
        /// </summary>
        public bool Rub(double u, double v, double ru, double rv, double dx = 0, double dy = 0, double strength = .2)
        {
            double c = u * Side, l = v * Side;
            double d = math.max(.6, ru * Side), m = math.max(.6, rv * Side);
            var h = math.sqrt(dx * dx + dy * dy); // HTML: Math.hypot
            double g = h != 0 ? dx / h : 0, b = h != 0 ? dy / h : 0;
            var x0 = (int)math.max(0, math.floor(c - d - 1));
            var x1 = (int)math.min(Side - 1, math.ceil(c + d + 1));
            var y0 = (int)math.max(0, math.floor(l - m - 1));
            var y1 = (int)math.min(Side - 1, math.ceil(l + m + 1));
            var changed = false;
            for (var s = y0; s <= y1; s++)
                for (var z = x0; z <= x1; z++)
                {
                    var cell = s * Side + z;
                    if (!_inside[cell]) continue;
                    double e = (z + .5 - c) / d, w = (s + .5 - l) / m;
                    var dist = e * e + w * w;
                    if (dist >= 1) continue;
                    var k = 1 - dist;
                    _wet[cell] = (float)math.max(_wet[cell], .6 + .4 * k);
                    if (_dirt[cell] == 0) continue;
                    int before = _dirt[cell];
                    var taken = (int)math.ceil(before * strength * k);
                    _dirt[cell] = (byte)math.max(0, before - taken);
                    changed = true;
                    if (h != 0 && taken > 6)
                    {
                        // HTML: a sujeira arrastada vai para a célula à frente do movimento, se ainda estiver suja (> 30).
                        var q = (int)JsRound(z + .5 + g * (d + .6) - .5);
                        var r = (int)JsRound(s + .5 + b * (m + .6) - .5);
                        if (q >= 0 && r >= 0 && q < Side && r < Side)
                        {
                            var ahead = r * Side + q;
                            if (_inside[ahead] && _dirt[ahead] > 30)
                                _dirt[ahead] = (byte)math.min(255, _dirt[ahead] + (int)JsRound(taken * .18));
                        }
                    }
                    if (before > LiveThreshold && _dirt[cell] <= LiveThreshold) _live[cell] = 1;
                }
            if (changed)
            {
                Version++;
                Active = true;
            }
            return changed;
        }

        /// <summary>
        /// Seca o úmido (some em ,5 s) e apaga o brilho (some em 1,2 s) depois de <paramref name="dt"/> segundos;
        /// fica inativa quando não há mais nada. HTML: e0.atualizar.
        /// </summary>
        public void Update(double dt)
        {
            if (!Active) return;
            var any = false;
            for (var t = 0; t < Cells; t++)
            {
                if (_wet[t] > 0)
                {
                    _wet[t] = (float)math.max(0, _wet[t] - dt / .5);
                    any = true;
                }
                if (_live[t] > 0)
                {
                    _live[t] = (float)math.max(0, _live[t] - dt / 1.2);
                    any = true;
                }
            }
            Version++;
            if (!any) Active = false;
        }

        /// <summary>Tira toda a sujeira de uma vez e marca a peça limpa (HTML: e0.limparTudo).</summary>
        /// <summary>
        /// A grade em texto, para o save da mesa: o base64 das 1024 células, linha a linha (HTML: paraTexto). O úmido e
        /// o brilho não entram.
        /// </summary>
        public string ToText() => System.Convert.ToBase64String(_dirt);

        /// <summary>
        /// Devolve a grade de um <see cref="ToText"/>: as células que o texto tem, e limpa com ,999 da fração limpa;
        /// texto inválido não muda nada (HTML: deTexto, sem o formato antigo de 16 × 16, que nenhum save do porte tem).
        /// </summary>
        public void FromText(string text)
        {
            byte[] bytes;
            try
            {
                bytes = System.Convert.FromBase64String(text ?? "");
            }
            catch (System.FormatException)
            {
                return;
            }
            System.Array.Copy(bytes, _dirt, math.min(bytes.Length, Cells));
            Version++;
            Clean = CleanFraction() >= TextCleanFraction;
        }

        // HTML: deTexto, limpa = fracaoLimpa() >= ,999.
        private const double TextCleanFraction = .999;

        public void CleanAll()
        {
            System.Array.Clear(_dirt, 0, Cells);
            Clean = true;
            Version++;
        }

        /// <summary>
        /// A limpeza rápida varrendo da esquerda para a direita: com o progresso <paramref name="t"/> (0 a 1), as
        /// colunas até floor(t · 33) ficam limpas, as 5 últimas delas molhadas. HTML: e0.varrer.
        /// </summary>
        public void Sweep(double t)
        {
            var o = (int)math.floor(math.clamp(t, 0, 1) * (Side + 1));
            for (var row = 0; row < Side; row++)
                for (var col = 0; col < math.min(Side, o); col++)
                {
                    var s = row * Side + col;
                    if (_dirt[s] > LiveThreshold) _live[s] = 1;
                    _dirt[s] = 0;
                    if (col > o - 6) _wet[s] = 1;
                }
            Version++;
            Active = true;
        }

        // HTML: gwCargaMascara. A carga da peça (,5 a 1) vezes uma sujeira de 190 a 255 por célula, mais forte perto da
        // borda da peça (distância de quarteirão até fora, exp(−(d − 1)/4)) e com manchas de um ruído de valor 4 × 4.
        private void Load(CutRandom s)
        {
            const int w = Side, h = Side;
            const float inf = 99;
            var load = .5 + .5 * s.Next();
            var d = new float[w * h];
            for (var i = 0; i < w * h; i++) d[i] = _inside[i] ? inf : 0;
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var i = y * w + x;
                    if (d[i] == 0) continue;
                    var v = d[i];
                    if (x > 0) v = math.min(v, d[i - 1] + 1);
                    if (y > 0) v = math.min(v, d[i - w] + 1);
                    if (x == 0 || y == 0 || x == w - 1 || y == h - 1) v = math.min(v, 1);
                    d[i] = v;
                }
            for (var y = h - 1; y >= 0; y--)
                for (var x = w - 1; x >= 0; x--)
                {
                    var i = y * w + x;
                    if (d[i] == 0) continue;
                    var v = d[i];
                    if (x < w - 1) v = math.min(v, d[i + 1] + 1);
                    if (y < h - 1) v = math.min(v, d[i + w] + 1);
                    d[i] = v;
                }

            var noise = new ValueNoise(s, (w + 9) / 10, (h + 9) / 10);
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var c = y * w + x;
                    if (!_inside[c]) continue;
                    var border = math.exp(-(d[c] - 1.0) / 4);
                    var rz = .7 + .6 * noise.At(x / 10.0, y / 10.0);
                    var value = JsRound((190 + s.NextInt(66)) * load * (.35 + .65 * border) * rz);
                    _dirt[c] = (byte)math.max(6, math.min(255, value));
                }
        }

        private static double JsRound(double x) => math.floor(x + .5);

        // HTML: gwVN, ruído de valor em (cw + 2) × (ch + 2) nós sorteados (Float32Array), interpolados com smoothstep.
        private readonly struct ValueNoise
        {
            private readonly float[] _a;
            private readonly int _stride;

            public ValueNoise(CutRandom rng, int cw, int ch)
            {
                _stride = cw + 2;
                _a = new float[(cw + 2) * (ch + 2)];
                for (var i = 0; i < _a.Length; i++) _a[i] = (float)rng.Next();
            }

            public double At(double x, double y)
            {
                double ix = math.floor(x), iy = math.floor(y), tx = x - ix, ty = y - iy;
                tx = tx * tx * (3 - 2 * tx);
                ty = ty * ty * (3 - 2 * ty);
                var i0 = (int)iy * _stride + (int)ix;
                double v00 = _a[i0], v10 = _a[i0 + 1], v01 = _a[i0 + _stride], v11 = _a[i0 + _stride + 1];
                return v00 + (v10 - v00) * tx + (v01 - v00) * ty + (v00 - v10 - v01 + v11) * tx * ty;
            }
        }
    }
}
