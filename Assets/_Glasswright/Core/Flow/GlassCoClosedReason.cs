namespace Glasswright.Core.Flow
{
    /// <summary>Por que a Glass Co. está fechada (B07). HTML: NV.lojaMotivo.</summary>
    public enum GlassCoClosedReason
    {
        /// <summary>Está aberta.</summary>
        None,

        /// <summary>O cartão do Sr. Hale está na correspondência (4faa821a).</summary>
        HalesCardInTheMail,

        /// <summary>Já houve entrega: abre amanhã, ou na segunda se hoje é sexta (cec51810 + NV.fds).</summary>
        OpensTomorrow,

        /// <summary>Só abre depois da primeira entrega (90aae023).</summary>
        AfterTheFirstDelivery,
    }
}
