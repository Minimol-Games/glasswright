namespace Glasswright.Core.State
{
    /// <summary>
    /// D10 · uma ferramenta que a Ada já apresentou na mesa (HTML: f.s.flags.ftue.ferr[id], {v: 1} com u e x).
    /// </summary>
    public sealed class ToolIntroRecord
    {
        /// <summary>O jogador usou a ferramenta depois da apresentação (HTML: u).</summary>
        public bool Used { get; set; }

        /// <summary>O bilhete passou um minuto sem uso e a fila seguiu (HTML: x).</summary>
        public bool Skipped { get; set; }
    }
}
