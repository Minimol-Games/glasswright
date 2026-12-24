using UnityEngine;

namespace Glasswright.Framework.Input
{
    /// <summary>
    /// A07 · um gesto da cena que segue o ponteiro onde ele estiver, e não ao longo de uma linha: a faca da massa corre
    /// pelo contorno da janela (HTML: n.fx com GWptr). Vai no mesmo objeto do <see cref="ISceneGesture"/>, que fica só
    /// com a tecla segurada.
    /// </summary>
    public interface IPointerTrack
    {
        /// <summary>Um quadro do ponteiro, enquanto a tecla não está segurando o gesto.</summary>
        /// <param name="camera">A câmera da cena.</param>
        /// <param name="pointer">Onde o ponteiro está, em pixels da tela.</param>
        /// <param name="onScene">O ponteiro está na cena, sem interface por cima.</param>
        /// <param name="pressed">O botão está apertado desde um aperto na cena.</param>
        /// <param name="deltaTime">Segundos desde o último quadro.</param>
        void Track(Camera camera, Vector2 pointer, bool onScene, bool pressed, double deltaTime);
    }
}
