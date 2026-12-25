namespace Glasswright.Core.Counter
{
    /// <summary>Onde está a atenção no balcão da Glass Co. (HTML: SCR.loja S.lvl).</summary>
    public enum CounterLevel
    {
        /// <summary>"shop": a prateleira, o gaveteiro e a bandeja.</summary>
        Shop,

        /// <summary>"book": as linhas do livro de pedidos.</summary>
        Book,

        /// <summary>"ask": a pergunta ao sair com linhas por pagar.</summary>
        Leaving,
    }
}
