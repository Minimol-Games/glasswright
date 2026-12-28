using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C12 · o mapa vivo desde que a tela abriu: o tempo, a virada da hora e o que o jogador mexeu (o sino da capela e as
    /// gaivotas). HTML: GWmv.enter, tick e brincar.
    /// </summary>
    public sealed class LivingMap
    {
        /// <summary>O toque acerta o sino a menos de 18 px e a gaivota a menos de 20 px do desenho.</summary>
        public const double BellReach = 18, GullReach = 20;

        /// <summary>Quanto dura a pena que cai, em segundos (HTML: 1.6).</summary>
        public const double FeatherSeconds = 1.6;

        private int _touches;
        private int _toyGull = -1, _toyKind;
        private double _toyAt;

        public LivingMap(int hour) => Hour = hour;

        /// <summary>Segundos desde que o mapa abriu (HTML: n.vt).</summary>
        public double Time { get; private set; }

        public int Hour { get; private set; }

        /// <summary>Quando a hora virou com o mapa aberto (HTML: n.vhT, −99 se já era assim).</summary>
        public double HourChangedAt { get; private set; } = -99;

        /// <summary>Quando o sino tocou, ou null (HTML: n.vBell).</summary>
        public double? BellAt { get; private set; }

        /// <summary>De onde caiu a pena e quando, ou null (HTML: n.vPena).</summary>
        public double2? FeatherFrom { get; private set; }
        public double FeatherAt { get; private set; }

        /// <summary>Passa o tempo; devolve se a hora virou. O sino toca na virada, menos com movimento reduzido.</summary>
        public bool Tick(double seconds, int hour, bool reducedMotion)
        {
            Time += seconds;
            if (hour == Hour) return false;
            Hour = hour;
            HourChangedAt = Time;
            if (!reducedMotion) BellAt = Time;
            return true;
        }

        /// <summary>O toque no mapa: o sino balança; a gaivota voa longe, faz uma volta, mergulha ou solta uma pena.</summary>
        public bool Touch(double2 at)
        {
            if (math.distance(at, LivingMapPlan.Bell) < BellReach)
            {
                BellAt = Time;
                return true;
            }
            // As gaivotas só voam de dia, e o desenho começa a aparecer com 1 s.
            if (Hour >= 2 || Time <= 1) return false;
            for (var i = 0; i < LivingMapPlan.Gulls; i++)
            {
                if (_toyGull >= 0 && Time - _toyAt < 1.5) return false;
                var gull = Gull(i, out _);
                if (math.distance(at, gull) >= GullReach) continue;
                _toyKind = ++_touches % 4;
                _toyGull = i;
                _toyAt = Time;
                if (_toyKind == 3)
                {
                    FeatherFrom = gull;
                    FeatherAt = Time;
                }
                return true;
            }
            return false;
        }

        /// <summary>A gaivota agora, com a reação ao toque (HTML: M.pos.gull).</summary>
        public double2 Gull(int index, out bool perched) => GullAt(index, Time, out perched);

        internal double2 GullAt(int index, double t, out bool perched)
        {
            var at = LivingMapPlan.Gull(index, t, out perched);
            if (_toyGull != index) return at;
            perched = false;
            var u = t - _toyAt;
            if (_toyKind == 0)
            {
                if (u >= 7) return at;
                var f = math.max(0, u < 4 ? u : 4 - (u - 4) * 4 / 3);
                return at + new double2(f * 70, -f * 55);
            }
            if (u >= 1.5) return at;
            if (_toyKind == 2) return at + new double2(0, 28 * math.sin(math.PI_DBL * math.min(u, 1.2) / 1.2));
            return at + new double2(14 * math.sin(u * 4.2), -14 * (1 - math.cos(u * 4.2)));
        }
    }
}
