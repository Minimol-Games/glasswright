namespace Glasswright.Core.Bench.Table
{
    /// <summary>D06 · a dica do medidor da solda (HTML: _gwMedidor, tx).</summary>
    public enum SolderMeterText
    {
        /// <summary>O ponteiro sobre a junta, sem o ferro seguro (HTML: "segure").</summary>
        Hold,

        /// <summary>O ferro seguro, antes da faixa dourada (HTML: "segurando…").</summary>
        Holding,

        /// <summary>O ferro seguro dentro da faixa dourada (HTML: "solte agora").</summary>
        ReleaseNow,

        /// <summary>O ferro seguro depois da faixa (HTML: "passou").</summary>
        Passed,
    }
}
