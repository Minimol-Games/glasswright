namespace Glasswright.Core.State
{
    /// <summary>
    /// D11 · o recorde de tempo de um vitral num corte e tamanho (HTML: f.s.recordes[chave] = {t, semAjuda, dia,
    /// tSemAjuda}).
    /// </summary>
    public sealed class TimeRecord
    {
        /// <summary>O melhor tempo, em segundos inteiros (HTML: t).</summary>
        public int Seconds { get; set; }

        /// <summary>O melhor tempo foi feito sem ajuda (HTML: semAjuda).</summary>
        public bool NoHelp { get; set; }

        /// <summary>O dia da campanha do melhor tempo (HTML: dia).</summary>
        public int Day { get; set; }

        /// <summary>
        /// O melhor tempo sem ajuda quando o recorde foi com ajuda, ou null (HTML: tSemAjuda).
        /// </summary>
        public int? NoHelpSeconds { get; set; }
    }
}
