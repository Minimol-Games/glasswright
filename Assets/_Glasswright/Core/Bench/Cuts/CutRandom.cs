using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// Gerador pseudoaleatório determinístico dos cortes. HTML: bancada C2 (mulberry32), com o mesmo
    /// estouro de 32 bits do Math.imul e a mesma semente de reserva quando a semente é 0.
    /// </summary>
    public sealed class CutRandom
    {
        private int _state;

        public CutRandom(uint seed)
        {
            _state = unchecked((int)(seed != 0 ? seed : 2654435769u));
        }

        /// <summary>Número em [0, 1). HTML: o().</summary>
        public double Next()
        {
            unchecked
            {
                _state += 1831565813;
                var a = _state;
                var t = (a ^ (int)((uint)a >> 15)) * (1 | a);
                t = (t + (t ^ (int)((uint)t >> 7)) * (61 | t)) ^ t;
                return (uint)(t ^ (int)((uint)t >> 14)) / 4294967296.0;
            }
        }

        /// <summary>Inteiro em [0, max). HTML: o.int(t) = floor(o()·t).</summary>
        public int NextInt(int max) => (int)math.floor(Next() * max);

        /// <summary>Número entre a e b. HTML: o.entre(t, r) = t + (r − t)·o().</summary>
        public double Between(double a, double b) => a + (b - a) * Next();
    }
}
