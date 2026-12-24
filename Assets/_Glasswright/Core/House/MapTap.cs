namespace Glasswright.Core.House
{
    /// <summary>O que o clique num alfinete de cliente faz no mapa (HTML: ln("mapa"), tap dos rt E01/E02/E05).</summary>
    public enum MapTap
    {
        /// <summary>Outro cliente: "{0} · nada para fazer aqui por enquanto." (eea2d9e6).</summary>
        NothingHere,

        /// <summary>Entregue ou instalada: a legenda c6b38b50 e a parede de memórias.</summary>
        Memories,

        /// <summary>Medida e sem o caixote na carroça: "Janela medida. Agora monte o vitral…" (aab965b3).</summary>
        BuildFirst,

        /// <summary>A rota até o cliente e a visita (medir a janela).</summary>
        Visit,

        /// <summary>A rota até o cliente e a instalação, com o caixote na carroça.</summary>
        Install,
    }
}
