using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · a mesa 3D: o canvas da bancada inclinado 13° para trás, em perspectiva de 1600 px, em volta do centro da
    /// tela (HTML: GWTILT, ligado fora do baixo consumo e do movimento reduzido). <see cref="Forward"/> leva um ponto
    /// do canvas à tela; <see cref="Inverse"/> traz o ponto da tela (o mouse) de volta ao canvas.
    /// </summary>
    public static class TableTilt
    {
        /// <summary>Inclinação em graus (HTML: GWTILT.A).</summary>
        public const double AngleDegrees = 13;

        /// <summary>Escala (HTML: GWTILT.S).</summary>
        public const double Scale = 1.0;

        /// <summary>Distância da perspectiva, em px (HTML: GWTILT.P).</summary>
        public const double Perspective = 1600;

        private static readonly double2 Center = new double2(TableLayout.ScreenWidth / 2, TableLayout.ScreenHeight / 2);

        /// <summary>Do canvas para a tela (HTML: GWTILT.fwd).</summary>
        public static double2 Forward(double2 p)
        {
            double a = AngleDegrees * math.PI_DBL / 180, c = math.cos(a), n = math.sin(a);
            double dx = p.x - Center.x, dy = p.y - Center.y;
            var w = 1 - Scale * dy * n / Perspective;
            return new double2(Center.x + Scale * dx / w, Center.y + Scale * dy * c / w);
        }

        /// <summary>Da tela para o canvas (HTML: GWTILT.inv).</summary>
        public static double2 Inverse(double2 p)
        {
            double a = AngleDegrees * math.PI_DBL / 180, c = math.cos(a), n = math.sin(a);
            double dx = p.x - Center.x, dy = p.y - Center.y;
            var y = dy / (Scale * (c + dy * n / Perspective));
            var w = 1 - Scale * y * n / Perspective;
            return new double2(Center.x + dx * w / Scale, Center.y + y);
        }
    }
}
