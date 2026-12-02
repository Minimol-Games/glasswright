namespace Glasswright.Core.Flow
{
    /// <summary>Resultado de levar uma prancha da pasta (NV.galLevar).</summary>
    public enum TakeResult
    {
        /// <summary>A prancha foi para a mesa, com o vidro debitado.</summary>
        OnTable,

        /// <summary>A mesa estava ocupada: a prancha foi para a estante, com o vidro debitado.</summary>
        ToRack,

        /// <summary>Faltava vidro: o que faltava foi pedido (pago) e a prancha espera na estante.</summary>
        OrderedGlassToRack,

        /// <summary>Faltava vidro e o jogador não pediu (ou não tinha xelins): nada mudou.</summary>
        ShortOfGlass,

        /// <summary>A mesma combinação já está na mesa ou na estante.</summary>
        Duplicate,
    }
}
