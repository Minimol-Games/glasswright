using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Tools
{
    /// <summary>
    /// E05, E08 · o que as demonstrações de "Como funciona" têm de regra: as 15 peças do desenho, o laço de 5,2 s, o tempo de
    /// cada parte e a legenda da vez. HTML: DEMOS, mkPieces, paintDemos, seg e ez.
    /// </summary>
    public static class ToolDemo
    {
        /// <summary>O laço, em segundos (HTML: paintDemos, 5200).</summary>
        public const double Loop = 5.2;

        private const int Columns = 5, Rows = 3, Side = 40;

        /// <summary>As peças do vitral (HTML: PCS), por linha a partir do alto.</summary>
        public static readonly IReadOnlyList<ToolDemoPiece> Pieces = MakePieces();

        private static readonly Dictionary<string, string> OfTools = new Dictionary<string, string>
        {
            ["L05"] = "pano", ["L04"] = "lupa", ["L02"] = "forma", ["L01"] = "cor", ["L03"] = "local",
            ["mesa_de_luz"] = "luz", ["filtro_de_chumbo"] = "chumbo", ["peca_contra_a_luz"] = "contra",
        };

        /// <summary>A demonstração de uma ferramenta da prateleira (HTML: FERR, dm), ou null.</summary>
        public static string OfTool(string toolId) => OfTools.TryGetValue(toolId, out var demo) ? demo : null;

        /// <summary>O instante do laço, de 0 a 1, <paramref name="seconds"/> depois de abrir (HTML: (now − t0) % 5200 / 5200).</summary>
        public static double At(double seconds) => seconds % Loop / Loop;

        /// <summary>Quanto da parte de <paramref name="a"/> a <paramref name="b"/> já passou, de 0 a 1, suave (HTML: seg, ez).</summary>
        public static double Part(double t, double a, double b)
        {
            var x = (t - a) / (b - a);
            return x < 0 ? 0 : x > 1 ? 1 : x * x * (3 - 2 * x);
        }

        /// <summary>
        /// Quanto o efeito da ferramenta está ligado, de 0 a 1: entra, fica e sai antes de o laço recomeçar (HTML: o k de cada
        /// demonstração). 0 nas que não ligam e desligam.
        /// </summary>
        public static double Effect(string demo, double t) => demo switch
        {
            "luz" or "chumbo" => Part(t, .3, .42) * (1 - Part(t, .9, .97)),
            "contra" => Part(t, .2, .4) * (1 - Part(t, .82, .95)),
            "cor" or "forma" => Part(t, .15, .6) * (1 - Part(t, .9, 1)),
            "borda" => Part(t, .25, .4) * (1 - Part(t, .9, .98)),
            "ref" => Part(t, .2, .34) * (1 - Part(t, .88, .97)),
            "espalhar" => Part(t, .12, .38) * (1 - Part(t, .6, .86)),
            _ => 0,
        };

        /// <summary>O passo do localizador: o quarto, o nono, o ponto e a peça no lugar (HTML: local, st).</summary>
        public static int LocatorStep(double t) => t < .3 ? 0 : t < .55 ? 1 : t < .8 ? 2 : 3;

        /// <summary>O instante dentro de uma das duas soldas do laço (HTML: ferro, ph).</summary>
        public static double SolderPhase(double t) => t * 2 % 1;

        /// <summary>Quanto o pano da preparação já esfregou (HTML: panoc, u).</summary>
        public static double Rubbed(double t) => Part(t, .12, .82);

        /// <summary>A legenda do instante, na ordem em que surgem; −1 sem legenda (HTML: o label de cada uma).</summary>
        public static int Caption(string demo, double t)
        {
            switch (demo)
            {
                case "luz":
                case "chumbo":
                case "borda":
                case "ref":
                    return Effect(demo, t) > .5 ? 1 : 0;
                case "cor":
                case "forma":
                    return Effect(demo, t) > .5 ? 0 : -1;
                case "local":
                    return LocatorStep(t);
                case "panoc":
                    return Rubbed(t) >= 1 ? 1 : 0;
                case "espalhar":
                    return t < .6 ? 0 : 1;
                case "ferro":
                    var phase = SolderPhase(t);
                    return phase < .12 ? 0 : phase > .7 ? 2 : 1;
                default:
                    return 0;
            }
        }

        // A ordem dos sorteios é a do HTML: os cantos da grade (só os de dentro andam) e, em cada peça, cor, chumbo, lugar,
        // giro e a poeira, que nenhuma demonstração usa.
        private static ToolDemoPiece[] MakePieces()
        {
            var r = new ToolDemoRandom(7);
            var corners = new List<double2>();
            for (var y = 0; y <= Rows; y++)
                for (var x = 0; x <= Columns; x++)
                {
                    var dx = x % Columns != 0 ? (r.Next() - .5) * .5 : 0;
                    var dy = y % Rows != 0 ? (r.Next() - .5) * .5 : 0;
                    corners.Add(new double2((x + dx) * Side, (y + dy) * Side));
                }
            var pieces = new ToolDemoPiece[Columns * Rows];
            for (var y = 0; y < Rows; y++)
                for (var x = 0; x < Columns; x++)
                {
                    var at = y * (Columns + 1) + x;
                    var polygon = new[] { corners[at], corners[at + 1], corners[at + Columns + 2], corners[at + Columns + 1] };
                    var home = (polygon[0] + polygon[1] + polygon[2] + polygon[3]) / 4;
                    for (var i = 0; i < polygon.Length; i++) polygon[i] -= home;
                    var sideX = x == 0 || x == Columns - 1;
                    var sideY = y == 0 || y == Rows - 1;
                    var color = (x + y * 2 + (int)(r.Next() * 2)) % 5;
                    var lead = r.Next() < .4;
                    var scatter = new double2(r.Next(), r.Next());
                    var rotation = (r.Next() - .5) * 1.6;
                    r.Next();
                    pieces[y * Columns + x] = new ToolDemoPiece(polygon, home, color,
                        sideX && sideY ? 0 : sideX || sideY ? 1 : 2, lead, scatter, rotation);
                }
            return pieces;
        }
    }
}
