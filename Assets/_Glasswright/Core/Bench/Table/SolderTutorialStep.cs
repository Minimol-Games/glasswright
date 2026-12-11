namespace Glasswright.Core.Bench.Table
{
    /// <summary>D06 · o passo do tutorial da primeira solda, o bilhete da Ada na mesa (HTML: _tut.passo, _gwTutSet).</summary>
    public enum SolderTutorialStep
    {
        /// <summary>Sem tutorial, ou antes de a solda esperar o ferro (HTML: passo −1).</summary>
        None,

        /// <summary>Levar o ferro até a junção que pisca (HTML: 0).</summary>
        Approach,

        /// <summary>O ferro sobre a junção: segurar (HTML: 1).</summary>
        Hold,

        /// <summary>O ferro seguro: soltar na faixa dourada (HTML: 2).</summary>
        Release,

        /// <summary>O toque curto (HTML: toque).</summary>
        Tap,

        /// <summary>Soltou cedo (HTML: pouca).</summary>
        Little,

        /// <summary>Passou do ponto (HTML: escorreu).</summary>
        Runny,

        /// <summary>A primeira gota limpa: o tutorial acaba (HTML: limpa).</summary>
        Clean,

        /// <summary>A primeira gota boa: o tutorial acaba (HTML: boa).</summary>
        Good,
    }
}
