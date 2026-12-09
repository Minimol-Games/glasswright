using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>D07 · o resultado de uma passada do pano no pó de giz. HTML: o retorno de P.escovar.</summary>
    public readonly struct PolishStroke
    {
        public PolishStroke(double progress, double clean, IReadOnlyList<double2> stamps, bool dust)
        {
            Progress = progress;
            Clean = clean;
            Stamps = stamps;
            Dust = dust;
        }

        /// <summary>A parte do pó já tirada, de 0 a 1 (HTML: prog = 1 − S/S0).</summary>
        public double Progress { get; }

        /// <summary>Quanto a célula sob o pano já está limpa, de 0 a 1, para o som (HTML: limpo).</summary>
        public double Clean { get; }

        /// <summary>
        /// Onde o pano tirou pó, em px do tabuleiro: a apresentação apaga as camadas com o gradiente radial de cada
        /// estampa (HTML: estampa, destination-out de raio 62).
        /// </summary>
        public IReadOnlyList<double2> Stamps { get; }

        /// <summary>Solta uma poeira no fim da passada (HTML: ftx_poeira a cada 60 px, fora do baixo consumo).</summary>
        public bool Dust { get; }
    }
}
