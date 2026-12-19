using System;

namespace Glasswright.Framework.Content
{
    /// <summary>O número de peças de uma mesa por vitral, corte, tamanho e escala (bancada z1).</summary>
    [Serializable]
    public struct PieceCountData
    {
        public string StainedGlass;
        public string Cut;
        public int Size;
        public string Scale;
        public int Pieces;
    }
}
