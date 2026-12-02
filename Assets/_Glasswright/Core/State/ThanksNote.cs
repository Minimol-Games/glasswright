namespace Glasswright.Core.State
{
    /// <summary>Agradecimento de uma encomenda por carta (HTML: item de de.thanksQ).</summary>
    public sealed class ThanksNote
    {
        public string OrderId { get; set; }

        /// <summary>Espera mais uma manhã antes de ir ao correio (wait).</summary>
        public bool Wait { get; set; }

        /// <summary>Já foi ao correio (mailed).</summary>
        public bool Mailed { get; set; }
    }
}
