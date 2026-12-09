namespace Glasswright.Core.Bench.Table
{
    /// <summary>D06 · a nota de uma gota de solda, pela hora em que o ferro foi solto (HTML: _gwNota).</summary>
    public enum SolderGrade
    {
        /// <summary>Soltou cedo demais: ficou pouca solda e a junta continua aberta (HTML: "pouca").</summary>
        Little,

        /// <summary>Perto da faixa dourada: a gota segura (HTML: "boa").</summary>
        Good,

        /// <summary>Dentro da faixa dourada (HTML: "limpa").</summary>
        Clean,

        /// <summary>Passou do ponto e escorreu: a junta continua aberta (HTML: "escorreu").</summary>
        Runny,
    }
}
