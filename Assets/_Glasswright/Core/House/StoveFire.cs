using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C02 · o fogão a lenha da oficina: a luz da brasa, que respira, e o vapor da chaleira quando a água ferve.
    /// HTML: o setInterval de me.ovenL e GWchaleira (T12, FORNO-02).
    /// </summary>
    public static class StoveFire
    {
        /// <summary>Quantas nuvens de vapor (HTML: me.o.gwVapor).</summary>
        public const int Puffs = 7;

        /// <summary>Quanto a fervura dura, em segundos (HTML: Wt(3.2)).</summary>
        public const double BoilSeconds = 3.2;

        /// <summary>A luz da brasa parada, no meio da respiração (movimento reduzido).</summary>
        public const double RestLight = 0.59;

        /// <summary>A intensidade da luz no three.js. HTML: 0,5 + 0,18 · b, com b = 0,5 + 0,5 · sen(1,3 t).</summary>
        public static double Breath(double seconds) => 0.5 + 0.18 * (0.5 + 0.5 * math.sin(seconds * 1.3));

        /// <summary>O andamento da fervura, de 0 a 1, com a curva dos tweens do HTML (Wt e $2: inOutCubic).</summary>
        public static double Progress(double seconds)
        {
            var t = math.saturate(seconds / BoilSeconds);
            return t < 0.5 ? 4 * t * t * t : 1 - math.pow(-2 * t + 2, 3) / 2;
        }

        /// <summary>Quanto a fervura soma à luz. HTML: 0,5 · sen(π c).</summary>
        public static double BoilLight(double progress) => 0.5 * math.sin(math.PI_DBL * progress);

        /// <summary>A idade da nuvem, de 0 a 1; nas pontas ela não aparece. HTML: c · 1,4 − k · 0,1.</summary>
        public static double PuffAge(double progress, int puff) => math.saturate(progress * 1.4 - puff * 0.1);

        /// <summary>Quanto a nuvem subiu, em metros. HTML: u · 0,7.</summary>
        public static double PuffRise(double age) => age * 0.7;

        /// <summary>O tamanho da nuvem. HTML: 0,6 + u · 1,6.</summary>
        public static double PuffScale(double age) => 0.6 + age * 1.6;

        /// <summary>A opacidade da nuvem. HTML: 0,5 · sen(π u).</summary>
        public static double PuffOpacity(double age) => 0.5 * math.sin(math.PI_DBL * age);
    }
}
