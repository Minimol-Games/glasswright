using System.Collections.Generic;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// Um corte pronto para a bancada: as peças com id, dados e contorno, os painéis de chumbo (só na estrutura) e o
    /// resultado do gerador, que traz as informações próprias de cada corte (grade, anéis…). HTML: retorno de B6.
    /// </summary>
    public sealed class BenchCut
    {
        public BenchCut(string glassId, CutKind kind, int size, bool figures, IReadOnlyList<BenchPiece> pieces,
            IReadOnlyList<LeadPanel> panels, IReadOnlyList<string> panelIds, ClassicCutResult classic = null,
            RadialCutResult radial = null, StructureCutResult structure = null)
        {
            GlassId = glassId;
            Kind = kind;
            Size = size;
            Figures = figures;
            Pieces = pieces;
            Panels = panels;
            PanelIds = panelIds;
            Classic = classic;
            Radial = radial;
            Structure = structure;
        }

        /// <summary>Id do vitral (V01…).</summary>
        public string GlassId { get; }

        public CutKind Kind { get; }

        /// <summary>Tamanho pedido (peças-alvo); 0 no chumbo e na estrutura, que não têm tabela de tamanhos.</summary>
        public int Size { get; }

        /// <summary>Clássico gerado com as peças figurativas ligadas.</summary>
        public bool Figures { get; }

        public IReadOnlyList<BenchPiece> Pieces { get; }

        /// <summary>Painéis de chumbo do corte de estrutura; vazio nos outros (HTML: chumbos).</summary>
        public IReadOnlyList<LeadPanel> Panels { get; }

        /// <summary>Id de cada painel, "&lt;vitral&gt;-e-c&lt;índice&gt;" (HTML: chumbos[i].id).</summary>
        public IReadOnlyList<string> PanelIds { get; }

        /// <summary>Resultado do clássico (grade), ou null.</summary>
        public ClassicCutResult Classic { get; }

        /// <summary>Resultado do radial (centro, raios, anéis), ou null.</summary>
        public RadialCutResult Radial { get; }

        /// <summary>Resultado da estrutura (grade de painéis), ou null.</summary>
        public StructureCutResult Structure { get; }
    }
}
