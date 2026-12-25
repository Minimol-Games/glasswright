using System;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C17 · dar corda: segurar a manivela por 1,2 s ou girá-la em círculo por três voltas, e as duas coisas se somam.
    /// Soltar no meio guarda o que já foi dado. HTML: o prog da manivela (hold, turns, circle, set).
    /// </summary>
    public sealed class CrankWinding
    {
        public const double HoldSeconds = 1.2;
        public const double Turns = 3;

        /// <summary>De 0 a 1.</summary>
        public double Progress { get; private set; }

        /// <summary>Voltas que a manivela já deu na tela (HTML: rotation.x = k · 6π).</summary>
        public double Rotation => Progress * Turns;

        public bool IsWound => Progress >= 1;

        public void Hold(double seconds) => Set(Progress + seconds / HoldSeconds);

        /// <summary>A mão deu um pedaço de volta em torno da manivela, para qualquer lado.</summary>
        /// <param name="radians">Diferença entre dois ângulos da mão; o salto de ±180° é desfeito.</param>
        public void Turn(double radians)
        {
            if (radians > Math.PI) radians -= 2 * Math.PI;
            if (radians < -Math.PI) radians += 2 * Math.PI;
            Set(Progress + Math.Abs(radians) / (2 * Math.PI * Turns));
        }

        public void Set(double progress) => Progress = Math.Min(1, Math.Max(0, progress));
    }
}
