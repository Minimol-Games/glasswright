using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C12 · onde está cada coisa do mapa vivo em cada instante, nos px do desenho do HTML (1000 × 614): carroça, trem,
    /// gaivotas, pessoas, fumaça, maré e as janelas que acendem. HTML: GWmv (px, CART, POSTE, GULLS, PESSOAS, predios, livre).
    /// </summary>
    public static class LivingMapPlan
    {
        public const double Width = 1000, Height = 614;

        /// <summary>O ciclo da carroça, do trem e do pouso da gaivota, em segundos (HTML: M.CICLO).</summary>
        public const double Cycle = 48;

        /// <summary>O instante do desenho parado, com movimento reduzido (HTML: red ? 14).</summary>
        public const double StillTime = 14;

        public const int Gulls = 3, People = 4, Puffs = 6;

        /// <summary>As janelas que acendem à noite, fora a da oficina (HTML: slice(0, 12)).</summary>
        public const int LitWindows = 12;

        /// <summary>O barco do cais (HTML: cx, cy).</summary>
        public static readonly double2 Boat = new double2(420, 556);

        /// <summary>O sino da capela (HTML: BELL).</summary>
        public static readonly double2 Bell = At(.62, .2) - new double2(46, 30);

        private static readonly double2 Post = new double2(638, 500);
        private static readonly double RailY = At(.68, .06).y + 16;
        private static readonly double2[] CartRoad = { At(.78, -.318), At(.5, -.345), At(.3, -.36), At(.12, -.34) };

        // HTML: GULLS (cx, cy, rx, ry, w, ph); só a última pousa no poste.
        private static readonly double[][] Orbits =
        {
            new[] { 440, 470, 95, 26, .5, 0 },
            new[] { 780, 565, 80, 22, -.42, 2 },
            new[] { 610, 525, 60, 18, .6, 4 },
        };

        private static readonly double2[] BuildingWindows = MakeBuildings();

        /// <summary>Um ponto do mapa (x e z do HTML) no desenho (HTML: px).</summary>
        public static double2 At(double x, double z) =>
            new double2((x / TownMapPlan.MapWidth + .5) * Width, (z / TownMapPlan.MapHeight + .5) * Height);

        /// <summary>O alfinete de um destino no desenho (HTML: Sf).</summary>
        public static double2 Pin(string id) => id switch
        {
            TownMap.Home => At(-.4, -.1),
            "E01" => At(.1, .14),
            "E02" => At(-.18, -.3),
            TownMap.GlassCo => At(.46, -.2),
            "E05" => At(.62, .2),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null),
        };

        /// <summary>Nada passa em cima de um alfinete nem da etiqueta dele (HTML: M.livre).</summary>
        public static bool Free(double2 at, IReadOnlyList<double2> pins)
        {
            for (var i = 0; i < pins.Count; i++)
            {
                var p = pins[i];
                if (math.distance(at, p) < 30) return false;
                if (at.x > p.x + 14 && at.x < p.x + 196 && at.y > p.y - 60 && at.y < p.y - 2) return false;
            }
            return true;
        }

        /// <summary>A carroça na estrada, ou null fora da passagem (HTML: M.pos.cart).</summary>
        public static double2? Cart(double t)
        {
            var phase = t % Cycle;
            return phase < 3 || phase > 21 ? (double2?)null : CartAt((phase - 3) / 18);
        }

        /// <summary>A carroça numa fração da estrada (HTML: polyAt(CART, f)).</summary>
        public static double2 CartAt(double fraction)
        {
            var total = 0.0;
            for (var k = 1; k < CartRoad.Length; k++) total += math.distance(CartRoad[k], CartRoad[k - 1]);
            var left = math.saturate(fraction) * total;
            for (var k = 1; ; k++)
            {
                var length = math.distance(CartRoad[k], CartRoad[k - 1]);
                if (left <= length || k == CartRoad.Length - 1) return math.lerp(CartRoad[k - 1], CartRoad[k], math.saturate(left / length));
                left -= length;
            }
        }

        /// <summary>Quanto a carroça aparece: entra e sai aos poucos (HTML: a = min(1, f·8, (1 − f)·5)).</summary>
        public static double CartFade(double t)
        {
            var f = (t % Cycle - 3) / 18;
            return math.min(1, math.min(f * 8, (1 - f) * 5));
        }

        /// <summary>O trem: chega, espera na estação e sai (HTML: M.pos.train); null fora da passagem.</summary>
        public static double2? Train(double t)
        {
            var phase = t % Cycle;
            if (phase < 22 || phase > 38) return null;
            var f = (phase - 22) / 16;
            var x = f < .3 ? math.lerp(1060, 966, Ease(f / .3)) : f < .7 ? 966 : math.lerp(966, 1060, Ease((f - .7) / .3));
            return new double2(x, TrainStop.y);
        }

        /// <summary>O trem parado na estação.</summary>
        public static double2 TrainStop => new double2(966, RailY - 6);

        /// <summary>A gaivota sem ninguém mexer com ela; a última pousa no poste (HTML: gullBase).</summary>
        public static double2 Gull(int index, double t, out bool perched)
        {
            perched = false;
            var phase = t % Cycle;
            var orbit = Orbit(index, t);
            if (index != Gulls - 1 || phase < 34 || phase >= 43) return orbit;
            if (phase < 36) return math.lerp(Orbit(index, t - phase + 34), Post, Ease((phase - 34) / 2));
            if (phase >= 41) return math.lerp(Post, orbit, Ease((phase - 41) / 2));
            perched = true;
            return Post;
        }

        private static double2 Orbit(int index, double t)
        {
            var g = Orbits[index];
            var a = g[5] + g[4] * t;
            return new double2(g[0] + g[2] * math.cos(a), g[1] + g[3] * math.sin(a * 1.3));
        }

        /// <summary>Quem anda pela cidade (HTML: PESSOAS).</summary>
        public static double2 Person(int index, double t) => index switch
        {
            0 => new double2(567 + 66 * (.5 + .5 * math.sin(t * .22)), 240),
            1 => new double2(633 + 44 * math.cos(t * .25), 240 + 44 * math.sin(t * .25)),
            2 => new double2(400 + 40 * (.5 + .5 * math.sin(t * .3 + 1)), 500),
            _ => new double2(650 + 140 * (.5 + .5 * math.sin(t * .15 + 2)), 436),
        };

        /// <summary>O vento do dia, que leva a fumaça (HTML: vento).</summary>
        public static double Wind(int day) => math.sin(day * 1.9) * .8;

        /// <summary>Quanto a maré avança: alta de manhã, baixa à noite, e 3 px de vaivém em 24 s (HTML: mare).</summary>
        public static double Tide(int hour, double t) => (hour == 0 ? 5 : hour == 1 ? 0 : -5) + 3 * math.sin(t * math.PI_DBL * 2 / 24);

        /// <summary>Uma baforada da chaminé: x, y, raio e opacidade (HTML: fumo).</summary>
        public static double4 Puff(int index, double2 chimney, double wind, double t, double offset, double strength = 1)
        {
            var age = (t + index * .67 + offset) % 4;
            var f = age / 4;
            return new double4(chimney.x + wind * f * 60 + math.sin(age * 2 + index + offset) * 3, chimney.y - f * 52,
                3.5 + f * 3.5, .5 * (1 - f) * math.min(1, f / .1) * strength);
        }

        /// <summary>As janelas que acendem à noite, da mais perto da padaria à mais longe (HTML: predios, lista).</summary>
        public static void Windows(IReadOnlyList<double2> pins, double2 bakery, List<double2> windows)
        {
            windows.Clear();
            foreach (var w in BuildingWindows)
                if (Free(w, pins)) windows.Add(w);
            windows.Sort((a, b) => math.distance(a, bakery).CompareTo(math.distance(b, bakery)));
            if (windows.Count > LitWindows) windows.RemoveRange(LitWindows, windows.Count - LitWindows);
        }

        // HTML: predios, o gerador da planta (TownMapPlan.Paper) refeito; as manchas do papel gastam 900 × 5 sorteios.
        private static double2[] MakeBuildings()
        {
            double r = 11;
            double Next() => (r = (r * 9301 + 49297) % 233280) / 233280;
            for (var u = 0; u < 900 * 5; u++) Next();
            var all = new double2[150];
            for (var u = 0; u < all.Length; u++)
            {
                var x = -.72 + Next() * 1.44;
                var z = -.44 + Next() * .62;
                Next();
                var w = 10 + Next() * 22;
                var h = 8 + Next() * 14;
                all[u] = At(x, z) + new double2(w / 3, h / 3);
            }
            return all;
        }

        private static double Ease(double t) => t * t * (3 - 2 * t);
    }
}
