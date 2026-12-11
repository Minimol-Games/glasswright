namespace Glasswright.Core.Bench.Table
{
    /// <summary>D07 · a opção do polimento (HTML: oficio.polimento, padrão "gesto").</summary>
    public enum PolishMode
    {
        /// <summary>O jogador passa o pano (HTML: "gesto").</summary>
        Gesture,

        /// <summary>A casa passa o pano sozinha em 1,7 s (HTML: "rapido").</summary>
        Quick,

        /// <summary>Sem polimento (HTML: "pular").</summary>
        Skip,
    }
}
