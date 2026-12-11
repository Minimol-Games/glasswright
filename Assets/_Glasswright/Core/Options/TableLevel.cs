namespace Glasswright.Core.Options
{
    /// <summary>D09 · o nível da mesa (HTML: f.s.mesa; H3, na ordem tranquila, normal, desafio).</summary>
    public enum TableLevel
    {
        /// <summary>Tranquila: encaixe folgado, o lugar certo brilha e o desenho fica no tabuleiro.</summary>
        Calm,

        /// <summary>Normal: encaixe normal e o desenho numa janela.</summary>
        Normal,

        /// <summary>Desafio: peças giradas, encaixe exato, sem referência, sem brilho e sem silhueta.</summary>
        Challenge,
    }
}
