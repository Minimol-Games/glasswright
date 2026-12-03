using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · a câmera da mesa como matriz de projeção: leva um ponto do mundo da mesa (px, y para baixo, z livre) ao
    /// clip, caindo no mesmo ponto de tela que <see cref="TableCamera.WorldToScreen"/>. Com a mesa 3D a matriz inclui
    /// a perspectiva da <see cref="TableTilt"/> (no HTML, o transform CSS do canvas), que é uma homografia do plano.
    /// </summary>
    public static class TableProjection
    {
        /// <summary>O z do mundo que cabe no volume de clip, para a frente e para trás.</summary>
        public const double DepthRange = 1000;

        /// <summary>Mundo da mesa → clip (x e y de −1 a 1, y para cima; w = o da perspectiva).</summary>
        public static double4x4 WorldToClip(TableCamera camera)
        {
            double z = camera.Zoom;
            // Mundo → tela lógica.
            var toScreen = new double4x4(
                z, 0, 0, camera.X,
                0, z, 0, camera.Y,
                0, 0, 1, 0,
                0, 0, 0, 1);
            // Tela → clip: x / 960 − 1, 1 − y / 540, com o w que vier da inclinação.
            double hw = TableLayout.ScreenWidth / 2, hh = TableLayout.ScreenHeight / 2;
            var toClip = new double4x4(
                1 / hw, 0, 0, -1,
                0, -1 / hh, 0, 1,
                0, 0, 1 / (2 * DepthRange), 0,
                0, 0, 0, 1);
            return math.mul(toClip, math.mul(camera.Tilted ? Tilt() : double4x4.identity, toScreen));
        }

        // HTML: GWTILT.fwd em coordenadas homogêneas. Com w = 1 − s·n·dy/P, a tela é (cx·w + s·dx, cy·w + s·c·dy) / w.
        private static double4x4 Tilt()
        {
            double a = TableTilt.AngleDegrees * math.PI_DBL / 180, c = math.cos(a), n = math.sin(a);
            double s = TableTilt.Scale, k = s * n / TableTilt.Perspective;
            double cx = TableLayout.ScreenWidth / 2, cy = TableLayout.ScreenHeight / 2, w0 = 1 + k * cy;
            return new double4x4(
                s, -cx * k, 0, cx * w0 - s * cx,
                0, s * c - cy * k, 0, cy * w0 - s * c * cy,
                0, 0, 1, 0,
                0, -k, 0, w0);
        }
    }
}
