namespace Glasswright.Core.Notebook
{
    /// <summary>O que é cada carta guardada no caderno (HTML: as chaves enc:, pag:, agr:, car: e ada).</summary>
    public enum NotebookLetterKind
    {
        /// <summary>A carta de uma encomenda.</summary>
        Order,

        /// <summary>O bilhete que veio com o pagamento.</summary>
        Payment,

        /// <summary>O agradecimento, que também está na parede de memórias.</summary>
        Thanks,

        /// <summary>Uma carta avulsa (o cartão do Sr. Hale, a galeria de Bath…).</summary>
        Loose,

        /// <summary>A carta da Ada, com a chave.</summary>
        Ada,
    }
}
