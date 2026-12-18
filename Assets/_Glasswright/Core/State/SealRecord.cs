namespace Glasswright.Core.State
{
    /// <summary>D11 · o selo de latão do Desafio num vitral (HTML: f.s.selos[vitral] = {corte, dia}).</summary>
    public sealed class SealRecord
    {
        /// <summary>O corte em que foi montado, id do HTML (HTML: corte).</summary>
        public string Cut { get; set; }

        /// <summary>O dia da campanha (HTML: dia).</summary>
        public int Day { get; set; }
    }
}
