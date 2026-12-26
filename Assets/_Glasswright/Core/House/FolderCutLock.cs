namespace Glasswright.Core.House
{
    /// <summary>E09 · se um corte da pasta pode ser escolhido (HTML: pastaCortes).</summary>
    public enum FolderCutLock
    {
        Open,

        /// <summary>Abre quando a encomenda que ensina o corte for entregue.</summary>
        TaughtByAnOrder,

        /// <summary>Só no jogo completo.</summary>
        FullGame,
    }
}
