using Unity.Mathematics;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D10 · o rótulo do girar na tela (HTML: a pílula do A5 acima do arco). Implementado pela view da UI; a bancada o
    /// recebe no Inspector e o move a cada quadro.
    /// </summary>
    public interface IBenchGestureLabel
    {
        /// <summary>
        /// Mostra a pílula centrada em <paramref name="center"/> (px da tela lógica de 1920 × 1080), na escala dada e
        /// com o alfa; <paramref name="gamepad"/> troca o texto para os ombros. Alfa 0 esconde.
        /// </summary>
        void Show(double2 center, float scale, float alpha, bool gamepad);
    }
}
