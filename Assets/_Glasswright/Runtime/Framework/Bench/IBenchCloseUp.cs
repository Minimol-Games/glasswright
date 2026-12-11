using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D08 · a peça contra a luz (F12; HTML: ws): o véu escuro sobre a mesa, o brilho quente e a peça acesa, maior, com
    /// a etiqueta do vidro embaixo. Implementado pela UI.
    /// </summary>
    public interface IBenchCloseUp
    {
        /// <summary>
        /// Mostra a peça (<paramref name="piece"/>, o desenho dela) com centro em <paramref name="center"/> e tamanho
        /// <paramref name="size"/> (px da tela lógica de 1920 × 1080), girada <paramref name="rotation"/> quartos de
        /// volta e espelhada com <paramref name="mirrored"/>; <paramref name="label"/> é o texto da etiqueta, ou null.
        /// </summary>
        void Show(PieceThumb piece, Vector2 center, Vector2 size, int rotation, bool mirrored, string label);

        /// <summary>Esconde a peça e o véu.</summary>
        void Hide();
    }
}
