namespace Glasswright.Core.Counter
{
    /// <summary>Em que pé está uma ferramenta do gaveteiro da Glass Co. (HTML: SCR.loja tSt).</summary>
    public enum CounterToolState
    {
        /// <summary>"ok": à venda.</summary>
        ForSale,

        /// <summary>"cart": anotada no livro.</summary>
        InBook,

        /// <summary>"way": paga, no pacote do correio.</summary>
        InPackage,

        /// <summary>"tem": já na prateleira da oficina.</summary>
        Owned,
    }
}
