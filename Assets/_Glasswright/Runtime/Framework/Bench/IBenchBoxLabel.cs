using Unity.Mathematics;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D13 · o rótulo "VIDROS" da tampa da caixa de vidros (HTML: _desenharCaixaVidros, o fillText na tampa).
    /// Implementado pela view da UI; a bancada o recebe no Inspector e o move a cada quadro.
    /// </summary>
    public interface IBenchBoxLabel
    {
        /// <summary>
        /// Mostra o rótulo com a linha de base centrada em <paramref name="baseline"/> (px da tela lógica de 1920 × 1080),
        /// na escala do zoom e com o alfa. Alfa 0 esconde.
        /// </summary>
        void Show(double2 baseline, float scale, float alpha);
    }
}
