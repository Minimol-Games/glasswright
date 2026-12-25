namespace Glasswright.Core.Notebook
{
    /// <summary>Em que pé está o pagamento de uma encomenda entregue (HTML: o Recibo de SCR.cad pgEnc).</summary>
    public enum ReceiptStatus
    {
        /// <summary>O vale foi aberto e o recibo está guardado.</summary>
        Paid,

        /// <summary>O vale está na correspondência, por abrir.</summary>
        InTheMail,

        /// <summary>O vale chega na manhã seguinte à entrega.</summary>
        OnTheWay,
    }
}
