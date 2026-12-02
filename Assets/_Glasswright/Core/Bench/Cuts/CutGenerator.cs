using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// D12 · gera um corte pronto para a bancada: chama o gerador do corte, calcula os dados de cada peça (pela
    /// rasterização no clássico e no radial, pelas regiões no chumbo e na estrutura) e dá id e contorno a cada peça.
    /// HTML: bancada B6 (sem o cache, que é o <see cref="CutCache"/>).
    /// </summary>
    public static class CutGenerator
    {
        /// <param name="figures">Peças figurativas do clássico (opção mesa.figuras); null desliga. Os outros cortes ignoram.</param>
        public static BenchCut Generate(StainedGlass glass, CutKind kind, int size, FigureSet figures = null)
        {
            ClassicCutResult classic = null;
            RadialCutResult radial = null;
            StructureCutResult structure = null;
            IReadOnlyList<CutPiece> pieces;
            IReadOnlyList<PieceTraits> traits;
            switch (kind)
            {
                case CutKind.Classic:
                    classic = ClassicCut.Generate(glass, size, figures);
                    pieces = classic.Pieces;
                    traits = CutTraits.FromRaster(glass, pieces);
                    break;
                case CutKind.Radial:
                    radial = RadialCut.Generate(glass, size);
                    pieces = radial.Pieces;
                    traits = CutTraits.FromRaster(glass, pieces);
                    break;
                case CutKind.Lead:
                    pieces = LeadCut.Generate(glass);
                    traits = CutTraits.FromRegions(glass, pieces);
                    break;
                case CutKind.Structure:
                    structure = StructureCut.Generate(glass);
                    pieces = structure.Pieces;
                    traits = CutTraits.FromRegions(glass, pieces);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }

            // HTML: s.id = `${e.id}-${a[0]}${o||""}-${i}`: a primeira letra do id do corte (o chumbo também é "c").
            var prefix = $"{glass.Id}-{kind.HtmlId()[0]}{(size != 0 ? size.ToString(CultureInfo.InvariantCulture) : "")}-";
            var bench = new BenchPiece[pieces.Count];
            for (var i = 0; i < pieces.Count; i++)
                bench[i] = new BenchPiece(prefix + i, pieces[i], traits[i], Largest(pieces[i].Polygons));

            var panels = structure?.Panels ?? Array.Empty<LeadPanel>();
            var panelIds = panels.Select((_, i) => $"{glass.Id}-e-c{i}").ToList();
            var withFigures = kind == CutKind.Classic && figures != null;
            return new BenchCut(glass.Id, kind, size, withFigures, bench, panels, panelIds, classic, radial, structure);
        }

        /// <summary>O polígono de maior área (o primeiro, no empate). HTML: Ya.</summary>
        private static double2[] Largest(IReadOnlyList<double2[]> polys)
        {
            var best = polys[0];
            foreach (var p in polys)
                if (Polygons.Area(p) > Polygons.Area(best)) best = p;
            return best;
        }
    }
}
