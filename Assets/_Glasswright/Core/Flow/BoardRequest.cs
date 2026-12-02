namespace Glasswright.Core.Flow
{
    /// <summary>O que o jogador escolheu na pasta da galeria (HTML: argumento de NV.galLevar).</summary>
    public readonly struct BoardRequest
    {
        public BoardRequest(string stainedGlass, string cut, int size, string scale)
        {
            StainedGlass = stainedGlass;
            Cut = cut;
            Size = size;
            Scale = scale;
        }

        public string StainedGlass { get; }
        public string Cut { get; }
        public int Size { get; }

        /// <summary>"real" ou "curta".</summary>
        public string Scale { get; }
    }
}
