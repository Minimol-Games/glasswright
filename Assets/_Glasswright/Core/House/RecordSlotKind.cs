namespace Glasswright.Core.House
{
    /// <summary>O que há numa divisória do gabinete de discos (HTML: GWL8slotTx, discOk).</summary>
    public enum RecordSlotKind
    {
        /// <summary>O disco está ali e pode tocar.</summary>
        Owned,

        /// <summary>Pedido pelo catálogo, chega com o carteiro.</summary>
        OnTheWay,

        /// <summary>Vaga: o disco está à venda no catálogo.</summary>
        Vacant,

        /// <summary>O disco só vem no jogo completo.</summary>
        NotInDemo,
    }
}
