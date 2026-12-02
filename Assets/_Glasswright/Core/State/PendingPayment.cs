namespace Glasswright.Core.State
{
    /// <summary>Pagamento a caminho pelo correio (HTML: item de de.pend).</summary>
    public sealed class PendingPayment
    {
        public string OrderId { get; set; }
        public int Total { get; set; }

        /// <summary>Partes do recibo (carta, peças, sujas, nível); null para a galeria.</summary>
        public Economy.OrderPayment? Parts { get; set; }

        /// <summary>Já virou carta de pagamento (mailed).</summary>
        public bool Mailed { get; set; }

        /// <summary>Vale da galeria de Bath (gal).</summary>
        public bool Gallery { get; set; }
    }
}
