using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · a mesa no gamepad (HTML: laço do controle). Gatilhos e analógico direito giram a "roda" de 60 px a cada
    /// 0,09 s; o analógico esquerdo anda o cursor virtual com zona morta e curva.
    /// </summary>
    public sealed class TablePad
    {
        /// <summary>Intervalo entre dois giros com o gatilho apertado (HTML: C9 = 0,09).</summary>
        public const double ZoomRepeat = .09;

        /// <summary>Um giro do gatilho, em px de roda (HTML: deltaY = −b · 60).</summary>
        public const double ZoomNotch = 60;

        /// <summary>Zona morta do analógico (HTML: X6 = 0,18).</summary>
        public const double DeadZone = .18;

        /// <summary>Velocidade do cursor com o analógico todo inclinado, em px/s (HTML: 1250).</summary>
        public const double MaxSpeed = 1250;

        private const double Curve = 1.7;

        private double _cooldown;

        /// <summary>
        /// Um quadro de <paramref name="dt"/> s com o zoom em <paramref name="direction"/> (1 aproxima, −1 afasta,
        /// 0 solto): o fator para <see cref="TableCamera.ZoomAt"/>, ou 1 quando não é hora de girar.
        /// </summary>
        public double ZoomTick(double dt, int direction, bool inverted)
        {
            _cooldown -= dt;
            if (direction == 0 || _cooldown > 0) return 1;
            _cooldown = ZoomRepeat;
            return TableCamera.WheelFactor(-direction * ZoomNotch, false, inverted);
        }

        /// <summary>Velocidade em px/s do analógico inclinado em <paramref name="stick"/> (HTML: ((n − X6)/(1 − X6))^1,7 · 1250).</summary>
        public static double2 StickVelocity(double2 stick)
        {
            var n = math.length(stick);
            if (n <= DeadZone) return double2.zero;
            return stick * (math.pow((n - DeadZone) / (1 - DeadZone), Curve) * MaxSpeed / n);
        }
    }
}
