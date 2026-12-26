namespace Glasswright.Core.House
{
    /// <summary>E09 · um tamanho oferecido pela pasta da galeria (HTML: os chips de .t07-linha).</summary>
    public readonly struct FolderSize
    {
        /// <summary>O <see cref="SalesToOpen"/> dos tamanhos que só existem no jogo completo (HTML: gw103_tamFechado devolve 9).</summary>
        public const int FullGame = -1;

        public FolderSize(int size, int pieces, int value, bool copy, int salesToOpen, bool giant)
        {
            Size = size;
            Pieces = pieces;
            Value = value;
            Copy = copy;
            SalesToOpen = salesToOpen;
            Giant = giant;
        }

        public int Size { get; }

        /// <summary>As peças que a mesa terá com este tamanho; nos gigantes, o próprio tamanho.</summary>
        public int Pieces { get; }

        /// <summary>Quanto Bath paga agora.</summary>
        public int Value { get; }

        /// <summary>A combinação já foi vendida.</summary>
        public bool Copy { get; }

        /// <summary>Vendas que faltam para abrir; 0 aberto, <see cref="FullGame"/> só no jogo completo.</summary>
        public int SalesToOpen { get; }

        public bool Giant { get; }

        public bool Open => SalesToOpen == 0;
    }
}
