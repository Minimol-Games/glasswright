namespace Glasswright.Core.Bench.Table
{
    /// <summary>D13 · de qual arte sai o desenho de uma peça solta (HTML: ftq_imgPeca, cvVerso).</summary>
    public enum LooseArt
    {
        /// <summary>A arte acesa (HTML: i.lit): mesa acesa e a peça dentro do tabuleiro, ou virada.</summary>
        Lit,

        /// <summary>A apagada com 40% da acesa por cima (HTML: ftq_mix): mesa acesa e a peça fora do tabuleiro.</summary>
        Mixed,

        /// <summary>A arte apagada (HTML: i.unlit): mesa apagada.</summary>
        Unlit,
    }
}
