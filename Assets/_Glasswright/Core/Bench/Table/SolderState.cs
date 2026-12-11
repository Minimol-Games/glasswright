namespace Glasswright.Core.Bench.Table
{
    /// <summary>D06 · em que ponto está a solda (HTML: estado do V7).</summary>
    public enum SolderState
    {
        /// <summary>O jogador fecha as juntas com o ferro (HTML: "esperando").</summary>
        Waiting,

        /// <summary>A solda automática fecha uma junta a cada ,5 s (HTML: "auto", oficio.solda "automatica").</summary>
        Auto,

        /// <summary>Todas fechadas: a luz corre a rede de chumbo por 1,5 s (HTML: "luz").</summary>
        Light,

        /// <summary>A solda acabou e a mesa segue para o polir (HTML: "fim", aoFim).</summary>
        End,
    }
}
