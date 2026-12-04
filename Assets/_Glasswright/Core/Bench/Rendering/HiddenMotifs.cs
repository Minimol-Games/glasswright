using System;
using System.Collections.Generic;
using System.Globalization;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · o motivo escondido de cada vitral: um desenho pequeno pintado em grisalha (gato, chave, sino…), num lugar
    /// fixo do desenho, que o jogador pode achar. HTML: bancada L0 (lugar) e Se (desenho), tabela Fe.
    /// </summary>
    public static class HiddenMotifs
    {
        private static readonly ArtColor LightInk = ArtColor.Rgba(246, 226, 176, .82);
        private static readonly ArtColor DarkInk = ArtColor.Rgba(58, 42, 32, .78);

        // HTML: Fe, o ponto procurado (fração da largura e da altura) e o desenho de cada vitral.
        private static readonly Dictionary<string, (double Rx, double Ry, HiddenMotifKind Kind)> Table =
            new Dictionary<string, (double, double, HiddenMotifKind)>
            {
                ["V01"] = (.84, .56, HiddenMotifKind.Cat),
                ["V02"] = (.78, .72, HiddenMotifKind.Ball),
                ["V03"] = (.22, .32, HiddenMotifKind.Glasses),
                ["V04"] = (.26, .24, HiddenMotifKind.Key),
                ["V05"] = (.34, .8, HiddenMotifKind.Bell),
                ["V06"] = (.3, .56, HiddenMotifKind.Mask),
                ["V07"] = (.24, .2, HiddenMotifKind.Ladybird),
                ["V08"] = (.8, .42, HiddenMotifKind.Paws),
                ["V09"] = (.74, .3, HiddenMotifKind.Fish),
                ["V10"] = (.5, .86, HiddenMotifKind.Signature),
                ["B01"] = (.25, .86, HiddenMotifKind.Brush),
                ["B02"] = (.32, .46, HiddenMotifKind.Train),
            };

        /// <summary>
        /// Onde fica o motivo do vitral, ou null se o vitral não tem motivo. Procura em anéis em volta do ponto da
        /// tabela a região com mais folga até o chumbo, preferindo o ponto mais perto. HTML: L0.
        /// </summary>
        public static HiddenMotifPlacement Place(StainedGlass glass)
        {
            if (glass == null || !Table.TryGetValue(glass.Id, out var entry)) return null;
            double o = math.max(glass.Width, glass.Height), t = .03 * o;
            var found = false;
            double bestX = 0, bestY = 0, bestDist = 0, bestScore = 0;
            StainedGlassRegion bestRegion = null;
            // O passo acumula em double, como no JS: 0,015 somado 6 vezes passa de 0,09 e esse anel não entra.
            for (double i = 0; i <= .09; i += .015)
                for (var n = 0; n < (i != 0 ? 12 : 1); n++)
                {
                    var a = n / 12.0 * Math.PI * 2;
                    var c = (entry.Rx + i * Math.Cos(a) * (o / glass.Width)) * glass.Width;
                    var l = (entry.Ry + i * Math.Sin(a) * (o / glass.Height)) * glass.Height;
                    StainedGlassRegion region = null;
                    foreach (var g in glass.Regions)
                        if (Polygons.Contains(g.Points, c, l)) { region = g; break; }
                    if (region == null) continue;
                    var m = DistanceToEdges(c, l, region.Points) - glass.LeadWidth;
                    var h = math.min(m, t * 1.4) - i * o * .2;
                    if (found && !(h > bestScore)) continue;
                    found = true;
                    (bestX, bestY, bestDist, bestScore, bestRegion) = (c, l, m, h, region);
                }
            if (!found) return null;
            return new HiddenMotifPlacement(entry.Kind, new double2(bestX, bestY),
                math.max(.012 * o, math.min(t, bestDist * .8)), Luminance(bestRegion.Color) < .42);
        }

        /// <summary>
        /// Pinta o motivo na arte com <paramref name="k"/> px por px do desenho. Não pinta se ficaria com menos de
        /// 2,2 px de raio. HTML: Se.
        /// </summary>
        public static void Draw(IArtCanvas e, StainedGlass glass, double k)
        {
            var p = Place(glass);
            if (p == null) return;
            var r = p.Radius * k;
            if (r < 2.2) return;
            e.Save();
            e.Translate(p.Center.x * k, p.Center.y * k);
            var s = p.Light ? LightInk : DarkInk;
            e.SetStroke(s);
            e.SetFill(s);
            e.LineWidth = math.max(.7, r * .12);

            void Circle(double cx, double cy, double rad, bool fill = false)
            {
                e.BeginPath();
                e.Arc(cx * r, cy * r, rad * r, 0, Math.PI * 2);
                if (fill) e.Fill();
                else e.Stroke();
            }

            void Polyline(params double[] c)
            {
                e.BeginPath();
                e.MoveTo(c[0] * r, c[1] * r);
                for (var i = 2; i < c.Length; i += 2) e.LineTo(c[i] * r, c[i + 1] * r);
                e.Stroke();
            }

            switch (p.Kind)
            {
                case HiddenMotifKind.Cat:
                    e.BeginPath();
                    e.Ellipse(0, .15 * r, .62 * r, .38 * r, 0, 0, Math.PI * 2);
                    e.Fill();
                    Circle(-.52, -.12, .26, true);
                    Polyline(-.7, -.3, -.66, -.52, -.52, -.36);
                    Polyline(-.42, -.34, -.34, -.54, -.3, -.3);
                    e.LineWidth *= 1.6;
                    e.BeginPath();
                    e.MoveTo(.55 * r, .25 * r);
                    e.QuadraticCurveTo(.95 * r, .1 * r, .6 * r, -.25 * r);
                    e.Stroke();
                    break;
                case HiddenMotifKind.Ball:
                    Circle(0, 0, .7);
                    Polyline(-.7, 0, .7, 0);
                    e.BeginPath();
                    e.Ellipse(0, 0, .32 * r, .7 * r, 0, 0, Math.PI * 2);
                    e.Stroke();
                    break;
                case HiddenMotifKind.Glasses:
                    Circle(-.4, 0, .3);
                    Circle(.4, 0, .3);
                    Polyline(-.1, -.05, .1, -.05);
                    Polyline(-.7, -.05, -.95, -.25);
                    Polyline(.7, -.05, .95, -.25);
                    break;
                case HiddenMotifKind.Key:
                    Circle(-.5, 0, .28);
                    Polyline(-.22, 0, .8, 0);
                    Polyline(.55, 0, .55, .26);
                    Polyline(.75, 0, .75, .3);
                    break;
                case HiddenMotifKind.Bell:
                    e.BeginPath();
                    e.MoveTo(-.5 * r, .4 * r);
                    e.QuadraticCurveTo(-.45 * r, -.6 * r, 0, -.6 * r);
                    e.QuadraticCurveTo(.45 * r, -.6 * r, .5 * r, .4 * r);
                    e.ClosePath();
                    e.Stroke();
                    Circle(0, .55, .12, true);
                    Polyline(0, -.6, 0, -.8);
                    break;
                case HiddenMotifKind.Mask:
                    e.BeginPath();
                    e.Ellipse(0, 0, .55 * r, .68 * r, 0, 0, Math.PI * 2);
                    e.Stroke();
                    Circle(-.2, -.15, .1, true);
                    Circle(.2, -.15, .1, true);
                    e.BeginPath();
                    e.Arc(0, .12 * r, .25 * r, .15 * Math.PI, .85 * Math.PI);
                    e.Stroke();
                    break;
                case HiddenMotifKind.Ladybird:
                    e.BeginPath();
                    e.Ellipse(0, .08 * r, .5 * r, .6 * r, 0, 0, Math.PI * 2);
                    e.Stroke();
                    Polyline(0, -.5, 0, .66);
                    Circle(0, -.62, .2, true);
                    Circle(-.25, -.05, .09, true);
                    Circle(.25, .2, .09, true);
                    Circle(-.22, .35, .08, true);
                    Circle(.24, -.15, .08, true);
                    break;
                case HiddenMotifKind.Paws:
                    foreach (var (c, l) in new[] { (-.4, .35), (.35, -.25) })
                    {
                        Circle(c, l, .17, true);
                        for (var d = 0; d < 4; d++)
                            Circle(c + (d - 1.5) * .13, l - .24 - (d % 3 != 0 ? .04 : 0), .06, true);
                    }
                    break;
                case HiddenMotifKind.Fish:
                    e.BeginPath();
                    e.Ellipse(-.1 * r, 0, .55 * r, .3 * r, 0, 0, Math.PI * 2);
                    e.Stroke();
                    Polyline(.42, 0, .8, -.3, .8, .3, .42, 0);
                    Circle(-.42, -.05, .06, true);
                    break;
                case HiddenMotifKind.Signature:
                    e.LineWidth *= 1.1;
                    Polyline(-.75, .45, -.6, -.45, -.3, .2, 0, -.45, .15, .45);
                    Polyline(.1, -.45, .42, .45, .75, -.45);
                    Polyline(-.85, .65, .85, .65);
                    break;
                case HiddenMotifKind.Brush:
                    Polyline(-.75, .75, .3, -.3);
                    e.BeginPath();
                    e.Ellipse(.48 * r, -.48 * r, .16 * r, .32 * r, Math.PI / 4, 0, Math.PI * 2);
                    e.Fill();
                    break;
                case HiddenMotifKind.Train:
                    e.StrokeRect(-.75 * r, -.3 * r, 1.1 * r, .6 * r);
                    e.StrokeRect(.35 * r, -.5 * r, .4 * r, .8 * r);
                    Circle(-.45, .45, .15, true);
                    Circle(.05, .45, .15, true);
                    Circle(.55, .45, .15, true);
                    Polyline(-.55, -.3, -.55, -.62);
                    break;
            }
            e.Restore();
        }

        // HTML: hi, a menor distância do ponto às arestas do polígono.
        private static double DistanceToEdges(double x, double y, IReadOnlyList<double2> p)
        {
            var d = double.PositiveInfinity;
            for (var i = 0; i < p.Count; i++)
            {
                var a = p[i];
                var b = p[(i + 1) % p.Count];
                d = math.min(d, Polygons.DistanceToSegment(x, y, a.x, a.y, b.x, b.y));
            }
            return d;
        }

        // HTML: gi, a luminância (0–1) de uma cor #rrggbb; cor que não se lê vale 0,6.
        private static double Luminance(string color)
        {
            var hex = (color ?? "").Replace("#", "");
            if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var a)) return .6;
            return (.299 * (a >> 16 & 255) + .587 * (a >> 8 & 255) + .114 * (a & 255)) / 255;
        }
    }
}
