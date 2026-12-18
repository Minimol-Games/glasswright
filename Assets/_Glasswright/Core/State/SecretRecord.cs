namespace Glasswright.Core.State
{
    /// <summary>
    /// D11 · o segredo achado num vitral (HTML: f.s.segredos[vitral] = {dia, quando, corte, motivo, como}).
    /// </summary>
    public sealed class SecretRecord
    {
        /// <summary>O dia da campanha em que foi achado (HTML: dia).</summary>
        public int Day { get; set; }

        /// <summary>O corte da mesa, id do HTML ("classico", "radial"…; HTML: corte).</summary>
        public string Cut { get; set; }

        /// <summary>O motivo, id do HTML ("gato", "chave"…; HTML: motivo).</summary>
        public string Motif { get; set; }

        /// <summary>Como foi achado: "luz" (contra a luz) ou "lupa" (HTML: como).</summary>
        public string How { get; set; }
    }
}
