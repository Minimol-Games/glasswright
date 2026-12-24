using Glasswright.Framework.Picking;
using UnityEngine;

namespace Glasswright.Framework.Input
{
    /// <summary>
    /// A07 · um gesto contínuo numa estação da cena, que corre nos dois sentidos ao longo de uma linha: arrastar com o
    /// ponteiro, ou segurar Enter/A, e soltar (HTML: prog com free, line, hold, gain, set e release).
    /// </summary>
    public interface ISceneGesture
    {
        /// <summary>A estação que se segura.</summary>
        Hotspot Handle { get; }

        /// <summary>A linha do gesto na cena, da posição 0 à 1 (HTML: prog.line).</summary>
        Vector3 LineStart { get; }

        Vector3 LineEnd { get; }

        double Position { get; }

        /// <summary>Segundos de 0 a 1 segurando a tecla (HTML: prog.hold).</summary>
        double HoldSeconds { get; }

        /// <summary>Quanto do movimento passa para a posição (HTML: prog.gain).</summary>
        double Gain(bool holdingKey, bool fine);

        /// <summary>
        /// Leva a uma posição (HTML: prog.set). O desvio é o da mão em relação à linha desde o aperto, em pixels da
        /// referência de 1080 de altura; 0 pela tecla.
        /// </summary>
        void Move(double position, double offsetPixels, double linePixels);

        /// <summary>As setas ajustam um passo enquanto se segura (HTML: n.key).</summary>
        void Nudge(int direction);

        /// <summary>Soltou (HTML: prog.release).</summary>
        void Release(double milliseconds, bool adjusted);
    }
}
