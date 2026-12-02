using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// Uma peça gerada por um corte (HTML: B6().pecas[i]): polígonos em px do desenho e o que o gerador
    /// sabe dela. Cada corte preenche só os seus campos (null nos outros), como no HTML. Os dados que o HTML tira da
    /// rasterização (família, borda, vizinhas…) entram num passo próprio.
    /// </summary>
    public sealed class CutPiece
    {
        public CutPiece(IReadOnlyList<double2[]> polygons, int? cell = null, int? tabs = null, int? straightEdges = null,
            string figure = null, int? ring = null, IReadOnlyList<int> regions = null)
        {
            Polygons = polygons;
            Cell = cell;
            Tabs = tabs;
            StraightEdges = straightEdges;
            Figure = figure;
            Ring = ring;
            Regions = regions;
        }

        /// <summary>Polígonos da peça (HTML: polys): arredondados a 0,1 px nos cortes gerados; no chumbo, as regiões do desenho.</summary>
        public IReadOnlyList<double2[]> Polygons { get; }

        /// <summary>Célula-semente no clássico (HTML: celula).</summary>
        public int? Cell { get; }

        /// <summary>Bordas com aba que apontam para fora, no clássico (HTML: abas); null na peça da figura.</summary>
        public int? Tabs { get; }

        /// <summary>Bordas internas retas, sem aba, no clássico (HTML: retos).</summary>
        public int? StraightEdges { get; }

        /// <summary>Nome da figura, se a peça é a figura de um bloco figurativo (HTML: figura).</summary>
        public string Figure { get; }

        /// <summary>Anel do corte radial, contando só os anéis com peças (HTML: anel).</summary>
        public int? Ring { get; }

        /// <summary>Índices das regiões do desenho que formam a peça, no corte de chumbo (HTML: regioes).</summary>
        public IReadOnlyList<int> Regions { get; }
    }
}
