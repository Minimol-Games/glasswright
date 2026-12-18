using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// A hora do dia da casa (C04): manhã, tarde ou noite, com o ambiente de cada cômodo (<c>ENV</c> do HTML).
    /// HTML: Nh (L26080) faz <c>ie.hour = (n + 3) % 3</c>; o dia novo volta à manhã; a rota do mapa pela manhã
    /// passa à tarde (<c>St.hour() === 0 &amp;&amp; (de.hour = 1)</c>).
    /// </summary>
    public static class HouseHour
    {
        public const int Morning = 0;
        public const int Afternoon = 1;
        public const int Night = 2;

        public const int Count = 3;

        /// <summary>Leva qualquer passo (±1 das setas) para uma das três horas.</summary>
        public static int Wrap(int hour) => ((hour % Count) + Count) % Count;

        /// <summary>A hora depois de sair pela rota do mapa (visita ou instalação).</summary>
        public static int AfterTrip(int hour) => hour == Morning ? Afternoon : hour;

        /// <summary>
        /// Rotação (x = inclinação, y = guinada, em graus) da luz do sol a partir do azimute e da elevação do HTML
        /// (<c>sun.setDir(az, el)</c>). O eixo do three.js espelhado dá guinada = deslocamento − azimute, com o
        /// deslocamento do cômodo (180 na loja e na oficina, cujo sol é um spot pela janela; 0 no pátio).
        /// </summary>
        public static double2 SunEuler(double azimuth, double elevation, double yawOffset)
        {
            var yaw = yawOffset - azimuth;
            yaw -= 360 * math.floor(yaw / 360);
            return new double2(elevation, yaw);
        }
    }
}
