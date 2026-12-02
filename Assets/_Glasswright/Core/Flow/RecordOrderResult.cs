namespace Glasswright.Core.Flow
{
    /// <summary>Resultado do cupom de pedido de discos (HTML: NV.discoPedir → "vazio" | "cheio" | "dinheiro" | true).</summary>
    public enum RecordOrderResult
    {
        Ordered,

        /// <summary>"vazio": nenhum disco válido no cupom.</summary>
        Nothing,

        /// <summary>"cheio": mais de 3 discos no cupom.</summary>
        TooMany,

        /// <summary>"dinheiro": a lata não tem o total.</summary>
        NotEnoughCoins,
    }
}
