using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// Ruído de valor da bancada: (cw + 2) × (ch + 2) nós sorteados (Float32Array), interpolados com smoothstep.
    /// HTML: gwVN, usado na carga da sujeira (D03) e no pó de giz do polimento (D07).
    /// </summary>
    internal readonly struct ValueNoise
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
