using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · os tempos do mouse sobre as peças: o clique duplo que vira a peça (HTML: dblclick do navegador; no
    /// Windows, 500 ms e 4 px) e o giro pela roda com a peça na mão, no máximo um a cada 160 ms (HTML: wheel, ultGiro).
    /// Tempos em segundos.
    /// </summary>
    public sealed class PieceClickTiming
    {
        public const double DoubleClickTime = .5;
        public const double DoubleClickDistance = 4;
        public const double WheelRotateInterval = .16;

        private double? _lastClick;
        private double2 _lastClickAt;
        private double? _lastWheelRotate;

        /// <summary>Conta um clique em <paramref name="screen"/> (px da tela); devolve se fecha um clique duplo.</summary>
        public bool Click(double time, double2 screen)
        {
            var isDouble = _lastClick.HasValue && time - _lastClick.Value <= DoubleClickTime &&
                           math.distance(screen, _lastClickAt) <= DoubleClickDistance;
            // Um terceiro clique começa outro par, como no navegador (detail 3 não é dblclick).
            _lastClick = isDouble ? (double?)null : time;
            _lastClickAt = screen;
            return isDouble;
        }

        /// <summary>A roda girou com a peça na mão; devolve se a peça gira agora.</summary>
        public bool WheelRotate(double time)
        {
            if (_lastWheelRotate.HasValue && time - _lastWheelRotate.Value <= WheelRotateInterval) return false;
            _lastWheelRotate = time;
            return true;
        }

        /// <summary>Outra peça na mão: o giro pela roda recomeça (HTML: ultGiro é da pegada).</summary>
        public void NewGrab() => _lastWheelRotate = null;
    }
}
