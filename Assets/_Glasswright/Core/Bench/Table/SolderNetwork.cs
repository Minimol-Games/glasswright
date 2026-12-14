using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D06 · a rede que a luz acende no fim da solda (HTML: _canvasJuntas): um canvas com o tabuleiro e
    /// <see cref="Pad"/> px de margem, a q px por px da mesa, com o contorno de cada região e a silhueta (caminhos
    /// fechados, junção e ponta redondas) traçados duas vezes: o brilho largo, desfocado <see cref="Blur"/> px, e o fio
    /// claro por cima. O desenho da solda o pinta em screen, recortado pelo círculo da luz (<see cref="SolderArt"/>).
    /// </summary>
    public static class SolderNetwork
    {
        /// <summary>A margem do canvas em volta do tabuleiro, em px da mesa (HTML: r = 30).</summary>
        public const double Pad = 30;

        /// <summary>O desfoque do brilho, em px do canvas (HTML: filter = "blur(4px)", que não segue o scale).</summary>
        public const double Blur = 4;

        /// <summary>A cor do brilho largo (HTML: rgba(255,190,90,.75)).</summary>
        public static readonly ArtColor GlowColor = ArtColor.Rgba(255, 190, 90, .75);

        /// <summary>A cor do fio claro (HTML: rgba(255,236,190,.85)).</summary>
        public static readonly ArtColor LineColor = ArtColor.Rgba(255, 236, 190, .85);

        /// <summary>A largura do brilho, em px da mesa (HTML: largura_chumbo · s · 2).</summary>
        public static double GlowWidth(StainedGlass glass) => glass.LeadWidth * TableBoardFit.For(glass).Scale * 2;

        /// <summary>A largura do fio, em px da mesa (HTML: max(1,1; largura_chumbo · s · ,4)).</summary>
        public static double LineWidth(StainedGlass glass) =>
            math.max(1.1, glass.LeadWidth * TableBoardFit.For(glass).Scale * .4);

        /// <summary>Os caminhos fechados, em px da mesa: cada região e, por último, a silhueta (HTML: j2 no Path2D).</summary>
        public static List<double2[]> Paths(StainedGlass glass)
        {
            var fit = TableBoardFit.For(glass);
            var paths = new List<double2[]>(glass.Regions.Count + 1);
            foreach (var region in glass.Regions) paths.Add(Map(region.Points, fit));
            paths.Add(Map(glass.Silhouette, fit));
            return paths;
        }

        /// <summary>O tamanho do canvas em px dele, na escala <paramref name="q"/> (HTML: z2, com ceil).</summary>
        public static int2 CanvasSize(double q) =>
            math.max(1, (int2)math.ceil((TableLayout.Board.zw + Pad * 2) * q));

        /// <summary>
        /// Onde o canvas é desenhado, em px da mesa: o canto do tabuleiro menos a margem, e o tamanho do canvas / q
        /// (HTML: drawImage(h, J.x − pad, J.y − pad, w / q, h / q)).
        /// </summary>
        public static double4 Rect(double q)
        {
            var size = CanvasSize(q);
            return new double4(TableLayout.Board.xy - Pad, size.x / q, size.y / q);
        }

        private static double2[] Map(double2[] points, TableBoardFit fit)
        {
            var mapped = new double2[points.Length];
            for (var i = 0; i < points.Length; i++) mapped[i] = fit.ToTable(points[i]);
            return mapped;
        }
    }
}
