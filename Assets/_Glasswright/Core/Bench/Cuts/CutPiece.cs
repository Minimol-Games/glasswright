using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// Uma peça gerada por um corte (HTML: B6().pecas[i]): polígonos em px do desenho e o que o gerador
    /// sabe dela. Os dados que o HTML tira da rasterização (família, borda, vizinhas…) entram num passo próprio.
    /// </summary>
    public sealed class CutPiece
    {
        public CutPiece(IReadOnlyList<double2[]> polygons, int cell, int? tabs, int straightEdges, string figure = null)
        {
            Polygons = polygons;
            Cell = cell;
            Tabs = tabs;
            StraightEdges = straightEdges;
            Figure = figure;
        }

        /// <summary>Polígonos da peça, arredondados a 0,1 px (HTML: polys).</summary>
        public IReadOnlyList<double2[]> Polygons { get; }

        /// <summary>Célula-semente no clássico (HTML: celula).</summary>
        public int Cell { get; }

        /// <summary>Bordas com aba que apontam para fora (HTML: abas); null na peça da figura.</summary>
        public int? Tabs { get; }

        /// <summary>Bordas internas retas, sem aba (HTML: retos).</summary>
        public int StraightEdges { get; }

        /// <summary>Nome da figura, se a peça é a figura de um bloco figurativo (HTML: figura).</summary>
        public string Figure { get; }
    }
}
