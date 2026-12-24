using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C07 · o vão da janela na parede do cômodo do cliente, com a silhueta real do vitral (HTML: GWSIL =
    /// v.silhueta / (W, H), shapeOf, ff(…, winPath(…)) e winFrame). As silhuetas do jogo são convexas, então o anel
    /// em volta do furo sai por raios a partir do centro, sem triangulador genérico.
    /// </summary>
    public static class WindowOpening
    {
        /// <summary>
        /// A silhueta em pixels do desenho (y para baixo) no quadrado unitário com y para cima, em sentido anti-horário.
        /// </summary>
        public static List<double2> Normalize(IReadOnlyList<double2> pixels, double width, double height)
        {
            var n = new List<double2>(pixels.Count);
            foreach (var p in pixels) n.Add(new double2(p.x / width, 1 - p.y / height));
            if (SignedArea(n) < 0) n.Reverse();
            return n;
        }

        /// <summary>
        /// A silhueta unitária no vão de <paramref name="width"/> × <paramref name="height"/> metros, centrado em
        /// <c>origin.x</c> e com o peitoril em <c>origin.y</c> (HTML: shapeOf(cx, sill, w, h)).
        /// </summary>
        public static List<double2> Place(IReadOnlyList<double2> unit, double2 origin, double width, double height)
        {
            var p = new List<double2>(unit.Count);
            foreach (var u in unit) p.Add(new double2(origin.x + (u.x - 0.5) * width, origin.y + u.y * height));
            return p;
        }

        /// <summary>
        /// A parede retangular [<paramref name="min"/>, <paramref name="max"/>] com o furo <paramref name="hole"/>
        /// (anti-horário): cada aresta do furo liga-se à borda pelos raios do centro, com os cantos no meio.
        /// </summary>
        public static OpeningRing WallRing(IReadOnlyList<double2> hole, double2 min, double2 max)
        {
            var n = hole.Count;
            var c = double2.zero;
            foreach (var p in hole) c += p;
            c /= n;
            var corners = new[] { new double2(max.x, min.y), max, new double2(min.x, max.y), min };
            var points = new List<double2>(hole);
            var rim = new int[n];
            var side = new int[n];
            for (var i = 0; i < n; i++)
            {
                rim[i] = points.Count;
                points.Add(Hit(c, hole[i] - c, min, max, out side[i]));
            }
            var tris = new List<int>();
            for (var i = 0; i < n; i++)
            {
                var j = (i + 1) % n;
                // O leque a partir da ponta i: borda i, os cantos entre os lados, borda j; depois fecha na ponta j.
                var prev = rim[i];
                for (var s = side[i]; s != side[j]; s = (s + 1) % 4)
                {
                    var corner = points.Count;
                    points.Add(corners[s]);
                    tris.Add(i); tris.Add(prev); tris.Add(corner);
                    prev = corner;
                }
                tris.Add(i); tris.Add(prev); tris.Add(rim[j]);
                tris.Add(i); tris.Add(rim[j]); tris.Add(j);
            }
            return new OpeningRing(points, tris, n);
        }

        // O raio c + d·t até a borda do retângulo; lado 0 embaixo, 1 direita, 2 em cima, 3 esquerda.
        private static double2 Hit(double2 c, double2 d, double2 min, double2 max, out int side)
        {
            var t = double.PositiveInfinity;
            side = 0;
            if (d.x > 0 && (max.x - c.x) / d.x < t) { t = (max.x - c.x) / d.x; side = 1; }
            if (d.x < 0 && (min.x - c.x) / d.x < t) { t = (min.x - c.x) / d.x; side = 3; }
            if (d.y > 0 && (max.y - c.y) / d.y < t) { t = (max.y - c.y) / d.y; side = 2; }
            if (d.y < 0 && (min.y - c.y) / d.y < t) { t = (min.y - c.y) / d.y; side = 0; }
            return c + d * t;
        }

        private static double SignedArea(IReadOnlyList<double2> p)
        {
            double a = 0;
            for (var i = 0; i < p.Count; i++) a += p[i].x * p[(i + 1) % p.Count].y - p[(i + 1) % p.Count].x * p[i].y;
            return a / 2;
        }
    }
}
