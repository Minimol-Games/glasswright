using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C10 · o cordão de massa em volta do caixilho: 384 anéis, cada um com a quantidade de massa (0 nada, 1 cheio) e a
    /// rugosidade (o caroço fresco, que some ao alisar). A malha só desenha estes números. HTML: H.pA, H.pRg e H.pFlat
    /// com H.puttyDep, H.puttyFrac, H.puttyCov e H.puttyQual.
    /// </summary>
    public sealed class PuttyBead
    {
        /// <summary>Anéis ao longo do contorno (HTML: PN).</summary>
        public const int Rings = 384;

        /// <summary>A quantidade a partir da qual o anel conta como vedado (HTML: 0.45).</summary>
        public const double SealedAmount = 0.45;

        // HTML: a passada esmaece em 4 anéis de cada lado.
        private const int Feather = 4;

        private readonly double[] _amount = new double[Rings];
        private readonly double[] _roughness = new double[Rings];

        /// <summary>Massa em cada anel (HTML: H.pA).</summary>
        public IReadOnlyList<double> Amount => _amount;

        /// <summary>Rugosidade de cada anel (HTML: H.pRg).</summary>
        public IReadOnlyList<double> Roughness => _roughness;

        /// <summary>O quanto o cordão sai da pedra: 0,8 fresco, 0,66 assentado (HTML: H.pFlat).</summary>
        public double Height { get; private set; } = 0.8;

        /// <summary>O raio do cordão no anel, em metros, com os caroços da massa fresca (HTML: rad, em H.puttySync).</summary>
        public double Radius(int ring)
        {
            var a = _amount[ring];
            return a > 0.004 ? 0.022 * math.max(0, a + _roughness[ring] * 0.3 * Noise(ring) * math.min(1, a * 3)) : 0;
        }

        /// <summary>O raio da fresta de luz que a massa ainda não fechou, em metros (HTML: fr, em H.puttySync).</summary>
        public double Gap(int ring)
        {
            var t = math.saturate(_amount[ring] / SealedAmount);
            return 0.036 * (1 - t * t * (3 - 2 * t));
        }

        /// <summary>Quanto do contorno está vedado, de 0 a 1 (HTML: H.puttyCov).</summary>
        public double Coverage => Average(SealedAmount);

        /// <summary>Quanto do contorno tem o cordão cheio, de 0 a 1 (HTML: H.puttyQual).</summary>
        public double Quality => Average(1);

        /// <summary>Massa lisa do começo até a fração dada do contorno (HTML: H.puttyFrac).</summary>
        public void Fill(double fraction)
        {
            var limit = fraction * Rings;
            for (var q = 0; q < Rings; q++)
            {
                _amount[q] = fraction >= 1 ? 1 : math.clamp(limit - q, 0, 3) / 3;
                _roughness[q] = 0;
            }
            Height = 0.8;
        }

        /// <summary>
        /// A faca passa de uma fração do contorno a outra. Onde falta massa, deposita; onde já há, alisa: puxa para o
        /// cordão cheio e tira os caroços. HTML: H.puttyDep(u0, u1, alvo, cru).
        /// </summary>
        /// <param name="from">Fração de onde a faca sai; pode passar de 1 ou ser negativa.</param>
        /// <param name="to">Fração aonde a faca chega, em qualquer sentido.</param>
        /// <param name="target">Quanta massa esta passada deixa.</param>
        /// <param name="lumps">Quão encaroçada ela sai.</param>
        public void Deposit(double from, double to, double target, double lumps)
        {
            var a = math.min(from, to) * Rings;
            var b = math.max(from, to) * Rings;
            var last = (int)math.ceil(b) + Feather;
            for (var q = (int)math.floor(a) - Feather; q <= last; q++)
            {
                var distance = q < a ? a - q : q > b ? q - b : 0;
                var f = distance <= 0 ? 1 : math.max(0, 1 - distance / Feather);
                var weight = f * f * (3 - 2 * f);
                if (weight <= 0) continue;
                var i = (q % Rings + Rings) % Rings;
                var had = _amount[i];
                if (had < target * weight)
                {
                    _roughness[i] = had > 0.05 ? math.lerp(_roughness[i], lumps * 0.5, weight) : lumps;
                    _amount[i] = target * weight;
                }
                else if (distance <= 0)
                {
                    _amount[i] = math.lerp(had, math.max(1, target), 0.35);
                    _roughness[i] *= 0.45;
                }
            }
        }

        /// <summary>
        /// A massa assenta: as falhas fecham, os caroços somem e o cordão baixa no chanfro. HTML: o fim da onda de
        /// n.GWmFim (a onda em si é animação).
        /// </summary>
        public void Settle()
        {
            Array.Fill(_amount, 1);
            Array.Clear(_roughness, 0, Rings);
            Height = 0.66;
        }

        // HTML: nz, o relevo fixo dos caroços ao longo do contorno.
        private static double Noise(int q) =>
            math.sin(q * 1.7) * 0.5 + math.sin(q * 0.61 + 1.3) * 0.35 + math.sin(q * 3.9 + 0.4) * 0.15;

        private double Average(double full)
        {
            var total = 0.0;
            foreach (var a in _amount) total += math.min(1, a / full);
            return total / Rings;
        }
    }
}
