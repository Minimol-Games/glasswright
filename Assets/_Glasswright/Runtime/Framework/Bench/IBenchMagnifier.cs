using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D08 · a lupa da mesa (F11; HTML: Cs e ftq_etiquetaLupa): o círculo com a mesa aumentada em volta do ponteiro, o
    /// aro de madeira e a etiqueta do vidro embaixo. Implementado pela UI.
    /// </summary>
    public interface IBenchMagnifier
    {
        /// <summary>
        /// Mostra a lupa com centro em <paramref name="center"/> (px da tela lógica de 1920 × 1080) e o pedaço aumentado
        /// da mesa em <paramref name="lens"/>; <paramref name="label"/> é o texto da etiqueta, ou null sem peça sob o
        /// ponteiro. <paramref name="lens"/> null esconde a lupa.
        /// </summary>
        void Show(Texture lens, Vector2 center, string label);

        /// <summary>
        /// O texto da etiqueta na língua do jogo: o nome do vidro (<paramref name="glass"/>, o id do HTML, como
        /// "catedral") e o da cor (<paramref name="family"/>, como "verdes"; null só o vidro) (HTML: ftq_nomeVidro).
        /// </summary>
        string Label(string glass, string family);
    }
}
