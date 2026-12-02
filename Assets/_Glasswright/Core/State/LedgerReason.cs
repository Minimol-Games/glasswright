namespace Glasswright.Core.State
{
    /// <summary>Motivo de uma linha do livro-caixa (B15). O texto na tela vem da localização, montado pela UI.</summary>
    public enum LedgerReason
    {
        /// <summary>Abertura no 1º dia: "A lata da Ada".</summary>
        AdaTin,

        /// <summary>Abertura depois do 1º dia: "Saldo anterior".</summary>
        PreviousBalance,

        /// <summary>Pagamento de encomendas: "título · cliente" de cada uma em <see cref="LedgerEntry.Ids"/>.</summary>
        OrderPayment,

        /// <summary>"Galeria Pembroke · vale".</summary>
        GalleryVoucher,

        /// <summary>Entrada sem motivo conhecido: "Vale recebido".</summary>
        Voucher,

        /// <summary>Vidro da Glass Co.: "folha, m²" (<see cref="LedgerEntry.Family"/>, <see cref="LedgerEntry.SquareMeters"/>).</summary>
        Glass,

        /// <summary>Ferramenta da Glass Co.: nome da ferramenta em <see cref="LedgerEntry.Ids"/>.</summary>
        Tool,

        /// <summary>Discos pelo catálogo: "Disco: nome" de cada um em <see cref="LedgerEntry.Ids"/>.</summary>
        Records,

        /// <summary>Saída sem motivo conhecido (ex.: pedido rápido da galeria): "Compra".</summary>
        Purchase,

        /// <summary>Lata e livro fora de passo: "Acerto da lata", sem inventar motivo.</summary>
        TinAdjustment,
    }
}
