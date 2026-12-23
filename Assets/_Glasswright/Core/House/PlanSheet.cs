using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// A planta azul das encomendas por correio (C11): onde a janela, a parede e as cotas ficam na folha de 1200 × 800.
    /// HTML: gwPlantaSVG.
    /// </summary>
    public sealed class PlanSheet
    {
        // HTML: bx = 150, by = 205, bw = 470, bh = 410.
        private const double BoxX = 150, BoxY = 205, BoxW = 470, BoxH = 410;

        // HTML: a hachura da parede a cada 18 px.
        private const double HatchStep = 18;

        public PlanSheet(string shape, double width, double height, IReadOnlyList<double2> silhouette)
        {
            Scale = math.min(BoxW / width, BoxH / height);
            var w = width * Scale;
            var h = height * Scale;
            var ox = BoxX + (BoxW - w) / 2;
            var oy = BoxY + (BoxH - h) / 2;
            Window = new double4(ox, oy, w, h);
            Wall = new double4(ox - 70, oy - 60, w + 140, h + 110);
            // HTML: Math.round(v.W * 0.15) = floor(x + 0,5).
            WidthCm = (int)math.floor(width * 0.15 + 0.5);
            HeightCm = (int)math.floor(height * 0.15 + 0.5);
            Round = shape != null && (shape.Contains("oculo") || shape.Contains("rosacea"));
            Outline = new double2[silhouette?.Count ?? 0];
            for (var i = 0; i < Outline.Length; i++)
                Outline[i] = new double2(ox + silhouette[i].x * Scale, oy + silhouette[i].y * Scale);
        }

        public double Scale { get; }

        /// <summary>A janela na folha: x, y, largura, altura (ox, oy, w, h).</summary>
        public double4 Window { get; }

        /// <summary>A parede em volta: x, y, largura, altura.</summary>
        public double4 Wall { get; }

        /// <summary>A silhueta do vitral na folha.</summary>
        public double2[] Outline { get; }

        public int WidthCm { get; }

        public int HeightCm { get; }

        /// <summary>Óculo ou rosácea: a cota diz "Ø", sem peitoril nem cota de altura.</summary>
        public bool Round { get; }

        /// <summary>A linha da cota de largura (HTML: dimY = oy + h + 92).</summary>
        public double WidthDimensionY => Window.y + Window.w + 92;

        /// <summary>A linha da cota de altura (HTML: dimX = ox − 104).</summary>
        public double HeightDimensionX => Window.x - 104;

        /// <summary>
        /// A hachura da parede: os trechos de cada linha a 45° que ficam na parede e fora da janela, como (x1, y1, x2, y2).
        /// HTML: as linhas de (wallX + k, wallY + wallH) a (wallX + k + wallH, wallY) no clipPath evenodd.
        /// </summary>
        public double4[] Hatch()
        {
            var r = Wall;
            var segs = new List<double4>();
            var cuts = new List<double>();
            for (var k = -r.w; k < r.z; k += HatchStep)
            {
                var a = new double2(r.x + k, r.y + r.w);
                var d = new double2(r.w, -r.w);
                // Recorta a linha no retângulo da parede: t ∈ [0, 1] ao longo de a + t·d.
                var t0 = math.max(0, (r.x - a.x) / d.x);
                var t1 = math.min(1, (r.x + r.z - a.x) / d.x);
                if (t1 <= t0) continue;
                cuts.Clear();
                cuts.Add(t0);
                for (var i = 0; i < Outline.Length; i++)
                {
                    var p = Outline[i];
                    var q = Outline[(i + 1) % Outline.Length];
                    if (Intersect(a, d, p, q, out var t) && t > t0 && t < t1) cuts.Add(t);
                }
                cuts.Add(t1);
                cuts.Sort();
                for (var i = 0; i + 1 < cuts.Count; i++)
                {
                    var m = a + d * ((cuts[i] + cuts[i + 1]) / 2);
                    if (cuts[i + 1] - cuts[i] < 1e-9 || Polygons.Contains(Outline, m.x, m.y)) continue;
                    var s = a + d * cuts[i];
                    var e = a + d * cuts[i + 1];
                    segs.Add(new double4(s, e));
                }
            }
            return segs.ToArray();
        }

        // O parâmetro t da reta a + t·d onde ela corta o segmento pq.
        private static bool Intersect(double2 a, double2 d, double2 p, double2 q, out double t)
        {
            var e = q - p;
            var den = d.x * e.y - d.y * e.x;
            t = 0;
            if (math.abs(den) < 1e-12) return false;
            var w = p - a;
            t = (w.x * e.y - w.y * e.x) / den;
            var u = (w.x * d.y - w.y * d.x) / den;
            return u >= 0 && u < 1;
        }
    }
}
