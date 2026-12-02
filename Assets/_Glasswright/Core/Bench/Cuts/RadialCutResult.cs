using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>Resultado do corte radial (HTML: Ha → { info, pecas }).</summary>
    public sealed class RadialCutResult
    {
        public RadialCutResult(double2 center, double2 semiAxes, IReadOnlyList<double> normalizedRadii,
            IReadOnlyList<int> rings, bool half, IReadOnlyList<CutPiece> pieces)
        {
            Center = center;
            SemiAxes = semiAxes;
            NormalizedRadii = normalizedRadii;
            Rings = rings;
            Half = half;
            Pieces = pieces;
        }

        /// <summary>Centro dos anéis, arredondado a 0,1 (HTML: info.centro).</summary>
        public double2 Center { get; }

        /// <summary>Semieixos da elipse dos anéis, arredondados a 0,1 (HTML: info.semi_eixos).</summary>
        public double2 SemiAxes { get; }

        /// <summary>Raio externo de cada anel, na elipse normalizada, a 0,001 (HTML: info.raios_norm).</summary>
        public IReadOnlyList<double> NormalizedRadii { get; }

        /// <summary>Peças de cada anel que ficou com peças (HTML: info.aneis).</summary>
        public IReadOnlyList<int> Rings { get; }

        /// <summary>Meia-lua ou arco abatido: anéis em meio círculo, com o centro na base (HTML: info.meio).</summary>
        public bool Half { get; }

        public IReadOnlyList<CutPiece> Pieces { get; }
    }
}
