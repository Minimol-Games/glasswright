using Glasswright.Core.House;

namespace Glasswright.UI.Paper
{
    /// <summary>E03 · uma família no registro: a baia da estante e a linha da prancheta, com os textos prontos.</summary>
    public sealed class RackRow
    {
        public string Family;
        public string Name;
        public bool Selected;

        /// <summary>Folhas em pé, de 0,1 m².</summary>
        public int Sheets;

        /// <summary>Folhas tracejadas, que ainda não chegaram.</summary>
        public int ComingSheets;

        /// <summary>"vazio", ou null com alguma folha.</summary>
        public string Empty;

        /// <summary>A etiqueta da baia: onde está o vidro que vem, ou null.</summary>
        public string TagTitle;
        public string TagText;

        public string Stock;

        /// <summary>"+N" além dos riscos desenhados, ou null.</summary>
        public string MoreMarks;

        /// <summary>"usei 0,3 dos verdes", ou null.</summary>
        public string Used;

        public string Coming;

        /// <summary>Onde está o que vem, ou null.</summary>
        public string ComingWhere;

        public string Need;

        /// <summary>"faltam 0,2", "✓ há na estante"…, ou null.</summary>
        public string NeedNote;
        public RackNeed State;
    }
}
