namespace Glasswright.Core.Notebook
{
    /// <summary>Em que pé está o vidro de uma cor (HTML: colaDe, st).</summary>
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

        /// <summary>"livro": anotado no livro do Sr. Hale, ainda não pago (E02).</summary>
        InTheBook,
    }
}
