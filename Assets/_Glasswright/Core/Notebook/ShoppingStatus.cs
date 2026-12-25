namespace Glasswright.Core.Notebook
{
    /// <summary>Em que pé está o vidro de uma cor (HTML: colaDe, st). O "livro" do balcão vem com a Glass Co. (E02).</summary>
    public enum ShoppingStatus
    {
        /// <summary>"sep": separado na estante para a encomenda aceita.</summary>
        SetAside,

        /// <summary>"tem": há na estante.</summary>
        InStock,

        /// <summary>"patio": na charrete, no pátio.</summary>
        InTheYard,

        /// <summary>"pago": pago, chega amanhã.</summary>
        Paid,

        /// <summary>"falta": falta levar.</summary>
        Missing,
    }
}
