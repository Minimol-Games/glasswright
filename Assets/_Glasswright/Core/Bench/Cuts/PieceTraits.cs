using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// O que a bancada sabe de uma peça além da geometria: família de cor, se toca a borda, se tem detalhe, de que
    /// regiões é feita, centro, vizinhas, se tem muito chumbo, área e forma. Alimenta os montes, a dica, o encaixe
    /// e as ferramentas. HTML: campos fam, borda, detalhe, regs, cx, cy, viz, chumbo (qa ou Ws) e area, forma (_7).
    /// </summary>
    public sealed class PieceTraits
    {
        public PieceTraits(ColorFamily family, bool touchesBorder, bool hasDetail,
            IReadOnlyList<(int Region, double Share)> regionShares, double2 center, IReadOnlyList<int> neighbors,
            bool heavyLead, double area, PieceShape shape)
        {
            Family = family;
            TouchesBorder = touchesBorder;
            HasDetail = hasDetail;
            RegionShares = regionShares;
            Center = center;
            Neighbors = neighbors;
            HeavyLead = heavyLead;
            Area = area;
            Shape = shape;
        }

        /// <summary>Família de cor dominante (HTML: fam).</summary>
        public ColorFamily Family { get; }

        /// <summary>A peça toca a borda da janela (HTML: borda).</summary>
        public bool TouchesBorder { get; }

        /// <summary>A peça tem um detalhe: olho, bico, vidro pintado ou traço de pintura (HTML: detalhe).</summary>
        public bool HasDetail { get; }

        /// <summary>Até 3 regiões do desenho com ao menos 8% da peça, da maior para a menor, em centésimos (HTML: regs).</summary>
        public IReadOnlyList<(int Region, double Share)> RegionShares { get; }

        /// <summary>Centro da peça, dentro dela, arredondado a 0,1 px (HTML: cx, cy).</summary>
        public double2 Center { get; }

        /// <summary>Índices das peças vizinhas, em ordem crescente (HTML: viz).</summary>
        public IReadOnlyList<int> Neighbors { get; }

        /// <summary>A peça está entre as 40% com mais chumbo para o seu tamanho (HTML: chumbo).</summary>
        public bool HeavyLead { get; }

        /// <summary>Área dos polígonos, em px² do desenho (HTML: area).</summary>
        public double Area { get; }

        /// <summary>Forma, para os montes por forma (HTML: forma).</summary>
        public PieceShape Shape { get; }
    }
}
