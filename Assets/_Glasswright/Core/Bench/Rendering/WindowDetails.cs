using System;
using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · os detalhes especiais que dois vitrais pintam por cima do vidro, em grisalha, conforme a etiqueta de cada
    /// região: no V01 o sol com raios e coroa de pontos, trigo, campo com sulcos, nuvens e flores da borda; no V10
    /// pétalas com nervuras, trevos, lancetas, fundos em losango, o centro e as joias da borda. Não desenha com menos
    /// de 0,18 px de arte por px de desenho. HTML: bancada Ve (ui para o V01, pi para o V10).
    /// </summary>
    public static class WindowDetails
    {
        private const double TwoPi = Math.PI * 2;

        // HTML: k1 (tinta marrom) e I6 (dourado).
        private static ArtColor Ink(double a) => ArtColor.Rgba(52, 36, 26, a);
        private static ArtColor Gold(double a) => ArtColor.Rgba(236, 196, 92, a);

        /// <summary>Se o vitral tem detalhes especiais.</summary>
        public static bool Has(StainedGlass glass) => glass.Id == "V01" || glass.Id == "V10";

        /// <summary>Pinta os detalhes do vitral, se ele tiver, com <paramref name="k"/> px por px do desenho. HTML: Ve.</summary>
        public static void Draw(IArtCanvas e, StainedGlass glass, double k)
        {
            if (k < .18) return;
            if (glass.Id == "V01") DrawV01(e, glass, k);
            else if (glass.Id == "V10") DrawV10(e, glass, k);
        }

        // HTML: ui.
        private static void DrawV01(IArtCanvas e, StainedGlass glass, double o)
        {
            var r = new CutRandom(CutHash.Fnv1a(glass.Id));
            foreach (var s in glass.Regions)
                switch (s.Tag)
                {
                    case "sol":
                        Clipped(e, s, o, () =>
                        {
                            var ce = Polygons.Centroid(s.Points);
                            double i = ce.x, n = ce.y;
                            var c = Bounds(s.Points);
                            var l = math.min(c.w, c.h) / 2;
                            var d = e.CreateRadialGradient(i * o, n * o, 0, i * o, n * o, l * o);
                            d.AddColorStop(0, Gold(.45));
                            d.AddColorStop(.7, Gold(.1));
                            d.AddColorStop(1, Ink(.25));
                            e.SetFill(d);
                            e.FillRect((i - l) * o, (n - l) * o, 2 * l * o, 2 * l * o);
                            e.SetStroke(Ink(.55));
                            e.LineWidth = math.max(.8, 1.6 * o);
                            e.BeginPath();
                            e.Arc(i * o, n * o, l * .72 * o, 0, 7);
                            e.Stroke();
                            e.SetFill(Ink(.5));
                            for (var m = 0; m < 24; m++)
                            {
                                var h = m / 24.0 * TwoPi;
                                e.BeginPath();
                                e.Arc((i + Math.Cos(h) * l * .84) * o, (n + Math.Sin(h) * l * .84) * o,
                                    math.max(.8, 1.6 * o), 0, 7);
                                e.Fill();
                            }
                            e.LineWidth = math.max(.6, .9 * o);
                            e.SetStroke(Ink(.3));
                            for (var m = 0; m < 48; m++)
                            {
                                var h = m / 48.0 * TwoPi;
                                e.BeginPath();
                                e.MoveTo((i + Math.Cos(h) * l * .3) * o, (n + Math.Sin(h) * l * .3) * o);
                                e.LineTo((i + Math.Cos(h) * l * .62) * o, (n + Math.Sin(h) * l * .62) * o);
                                e.Stroke();
                            }
                        });
                        break;
                    case "raio":
                        Clipped(e, s, o, () =>
                        {
                            Glow(e, s, o, .16, 7);
                            Veins(e, s, o, .38, 0);
                        });
                        break;
                    case "trigo":
                        Clipped(e, s, o, () =>
                        {
                            var ax = new Axis(s.Points, o);
                            var g = ax.HalfWidth;
                            e.SetFill(Gold(.25));
                            e.BeginPath();
                            Path(e, s.Points, o);
                            e.Fill();
                            e.SetStroke(Ink(.6));
                            e.LineWidth = math.max(.7, 1.2 * o);
                            e.BeginPath();
                            ax.MoveTo(e, ax.A0 * .8, 0);
                            ax.LineTo(e, ax.A1 * .8, 0);
                            e.Stroke();
                            e.LineWidth = math.max(.5, .8 * o);
                            foreach (var side in new[] { 1.0, -1.0 })
                            {
                                e.BeginPath();
                                ax.MoveTo(e, ax.A0 * .4, side * g * .15);
                                ax.QuadTo(e, 0, side * g * .7, ax.A1 * .5, side * g * .2);
                                e.Stroke();
                            }
                            Glow(e, s, o, .18, 4);
                        });
                        break;
                    case "haste":
                        Clipped(e, s, o, () => Glow(e, s, o, .2, 3));
                        break;
                    case "campo":
                        Clipped(e, s, o, () =>
                        {
                            var i = Bounds(s.Points);
                            var n = math.max(4, (int)math.floor(i.h / 9 + .5));
                            var c = r.Next() * 6;
                            e.SetStroke(Ink(.24));
                            e.LineWidth = math.max(.6, 1 * o);
                            for (var l = 0; l < n; l++)
                            {
                                var d = i.y + i.h * (l + .5) / n;
                                e.BeginPath();
                                for (var m = i.x - 4; m <= i.x + i.w + 4; m += 6)
                                {
                                    var h = d + Math.Sin(m * .03 + c + l * .4) * 2.5;
                                    if (m == i.x - 4) e.MoveTo(m * o, h * o);
                                    else e.LineTo(m * o, h * o);
                                }
                                e.Stroke();
                            }
                            Glow(e, s, o, .14, 9);
                        });
                        break;
                    case "fundo":
                        Clipped(e, s, o, () =>
                        {
                            Glow(e, s, o, .12, 12);
                            var i = Bounds(s.Points);
                            // O sorteio só acontece quando a região é grande (o && do JS).
                            if (!(i.w > 60 && i.h > 40 && r.Next() < .6)) return;
                            var n = i.x + i.w * r.Between(.3, .7);
                            var c = i.y + i.h * r.Between(.3, .6);
                            var l = math.min(i.w, 90) * .45;
                            e.SetStroke(Ink(.32));
                            e.LineWidth = math.max(.7, 1.1 * o);
                            e.BeginPath();
                            e.MoveTo((n - l) * o, c * o);
                            e.BezierCurveTo((n - l) * o, (c - 10) * o, (n - l * .4) * o, (c - 14) * o,
                                (n - l * .2) * o, (c - 6) * o);
                            e.BezierCurveTo(n * o, (c - 18) * o, (n + l * .6) * o, (c - 14) * o, (n + l * .5) * o,
                                (c - 4) * o);
                            e.BezierCurveTo((n + l) * o, (c - 6) * o, (n + l) * o, c * o, (n + l * .8) * o,
                                (c + 2) * o);
                            e.Stroke();
                        });
                        break;
                    case "borda":
                        Clipped(e, s, o, () =>
                        {
                            var ce = Polygons.Centroid(s.Points);
                            var c = Bounds(s.Points);
                            var l = math.min(c.w, c.h) * .3;
                            e.SetStroke(Ink(.5));
                            e.LineWidth = math.max(.6, 1 * o);
                            for (var d = 0; d < 4; d++)
                            {
                                var m = d * Math.PI / 2 + Math.PI / 4;
                                e.BeginPath();
                                e.Ellipse((ce.x + Math.Cos(m) * l * .55) * o, (ce.y + Math.Sin(m) * l * .55) * o,
                                    l * .5 * o, l * .26 * o, m, 0, 7);
                                e.Stroke();
                            }
                            e.SetFill(Ink(.5));
                            e.BeginPath();
                            e.Arc(ce.x * o, ce.y * o, math.max(.8, l * .18 * o), 0, 7);
                            e.Fill();
                            Glow(e, s, o, .14, 4);
                        });
                        break;
                }
        }

        // HTML: pi.
        private static void DrawV10(IArtCanvas e, StainedGlass glass, double o)
        {
            foreach (var r in glass.Regions)
                switch (r.Tag)
                {
                    case "petala":
                        Clipped(e, r, o, () =>
                        {
                            Glow(e, r, o, .2, 6);
                            Veins(e, r, o, .48, 3);
                        });
                        break;
                    case "trevo":
                        Clipped(e, r, o, () =>
                        {
                            var ce = Polygons.Centroid(r.Points);
                            var n = Bounds(r.Points);
                            var c = math.min(n.w, n.h) * .22;
                            e.SetStroke(Ink(.5));
                            e.LineWidth = math.max(.7, 1.2 * o);
                            e.BeginPath();
                            for (var l = 0; l < 4; l++)
                            {
                                var d = l * Math.PI / 2;
                                e.MoveTo((ce.x + Math.Cos(d) * c * 1.4 + c) * o, (ce.y + Math.Sin(d) * c * 1.4) * o);
                                e.Arc((ce.x + Math.Cos(d) * c * 1.4) * o, (ce.y + Math.Sin(d) * c * 1.4) * o, c * o, 0,
                                    7);
                            }
                            e.Stroke();
                            Glow(e, r, o, .18, 6);
                        });
                        break;
                    case "lanceta":
                        Clipped(e, r, o, () =>
                        {
                            var ax = new Axis(r.Points, o);
                            var h = ax.HalfWidth;
                            e.SetStroke(Ink(.45));
                            e.LineWidth = math.max(.7, 1.1 * o);
                            foreach (var g in new[] { -h * .45, h * .45 })
                            {
                                e.BeginPath();
                                ax.MoveTo(e, ax.A0 * .7, g);
                                ax.LineTo(e, ax.A1 * .7, g);
                                e.Stroke();
                            }
                            Glow(e, r, o, .2, 5);
                        });
                        break;
                    case "fundo_petalas":
                    case "fundo_lancetas":
                    case "fundo_trevos":
                        Clipped(e, r, o, () =>
                        {
                            Lattice(e, r, o, 12, .3);
                            Glow(e, r, o, .16, 8);
                        });
                        break;
                    case "centro":
                        Clipped(e, r, o, () =>
                        {
                            var ce = Polygons.Centroid(r.Points);
                            var n = Bounds(r.Points);
                            var c = math.min(n.w, n.h) / 2;
                            e.SetFill(Gold(.3));
                            e.BeginPath();
                            e.Arc(ce.x * o, ce.y * o, c * .9 * o, 0, 7);
                            e.Fill();
                            e.SetStroke(Ink(.5));
                            e.LineWidth = math.max(.6, o);
                            foreach (var l in new[] { .35, .62 })
                            {
                                e.BeginPath();
                                e.Arc(ce.x * o, ce.y * o, c * l * o, 0, 7);
                                e.Stroke();
                            }
                            for (var l = 0; l < 12; l++)
                            {
                                var d = l / 12.0 * TwoPi;
                                e.BeginPath();
                                e.Arc((ce.x + Math.Cos(d) * c * .78) * o, (ce.y + Math.Sin(d) * c * .78) * o,
                                    c * .09 * o, 0, 7);
                                e.Stroke();
                            }
                        });
                        break;
                    case "borda":
                        Clipped(e, r, o, () =>
                        {
                            var ce = Polygons.Centroid(r.Points);
                            var n = Bounds(r.Points);
                            var c = math.min(n.w, n.h) * .22;
                            e.SetFill(Ink(.45));
                            e.BeginPath();
                            e.Arc(ce.x * o, ce.y * o, math.max(.8, c * o), 0, 7);
                            e.Fill();
                            e.SetFill(Gold(.5));
                            e.BeginPath();
                            e.Arc(ce.x * o, ce.y * o, math.max(.5, c * .45 * o), 0, 7);
                            e.Fill();
                            Glow(e, r, o, .15, 4);
                        });
                        break;
                    case "anel_joias":
                        Clipped(e, r, o, () => Glow(e, r, o, .2, 5));
                        break;
                }
        }

        // HTML: s3, desenha recortado pela região.
        private static void Clipped(IArtCanvas e, StainedGlassRegion region, double o, Action draw)
        {
            e.Save();
            e.BeginPath();
            Path(e, region.Points, o);
            e.Clip();
            draw();
            e.Restore();
        }

        // HTML: y3, contorno escuro por dentro da região (dois traços, o largo mais claro).
        private static void Glow(IArtCanvas e, StainedGlassRegion region, double o, double t = .2, double r = 10)
        {
            e.SetStroke(Ink(t));
            e.LineWidth = r * o;
            e.BeginPath();
            Path(e, region.Points, o);
            e.Stroke();
            e.SetStroke(Ink(t * .6));
            e.LineWidth = r * 2 * o;
            e.Stroke();
        }

        // HTML: Me, nervura central ao longo do eixo da região e r pares de nervuras laterais.
        private static void Veins(IArtCanvas e, StainedGlassRegion region, double o, double t = .5, int r = 4)
        {
            var ax = new Axis(region.Points, o);
            e.SetStroke(Ink(t));
            e.LineWidth = math.max(.8, 1.4 * o);
            e.BeginPath();
            ax.MoveTo(e, ax.A0 * .85, 0);
            ax.LineTo(e, ax.A1 * .85, 0);
            e.Stroke();
            e.LineWidth = math.max(.6, .9 * o);
            for (var h = 1; h <= r; h++)
            {
                var g = ax.A0 * .7 + (ax.A1 * .7 - ax.A0 * .7) * ((double)h / (r + 1));
                var b = ax.HalfWidth * .75;
                e.BeginPath();
                ax.MoveTo(e, g, 0);
                ax.QuadTo(e, g + b * .3, b * .5, g + b * .5, b);
                e.Stroke();
                e.BeginPath();
                ax.MoveTo(e, g, 0);
                ax.QuadTo(e, g + b * .3, -b * .5, g + b * .5, -b);
                e.Stroke();
            }
        }

        // HTML: mi, losangos pela caixa da região e um ponto em cada cruzamento de cima.
        private static void Lattice(IArtCanvas e, StainedGlassRegion region, double o, double t = 14, double r = .34)
        {
            var s = Bounds(region.Points);
            var i = t * o;
            e.SetStroke(Ink(r));
            e.LineWidth = math.max(.6, .9 * o);
            e.BeginPath();
            for (var n = -s.h * o; n < (s.w + s.h) * o; n += i)
            {
                e.MoveTo(s.x * o + n, s.y * o);
                e.LineTo(s.x * o + n + s.h * o, s.y * o + s.h * o);
                e.MoveTo(s.x * o + n + s.h * o, s.y * o);
                e.LineTo(s.x * o + n, s.y * o + s.h * o);
            }
            e.Stroke();
            e.SetFill(Ink(r * 1.2));
            for (var n = 0; n * i < (s.w + s.h) * o; n++)
                for (var c = 0; c * i < (s.w + s.h) * o; c++)
                {
                    double l = s.x * o + n * i, d = s.y * o + c * i;
                    if (l > (s.x + s.w) * o + i || d > (s.y + s.h) * o + i) continue;
                    e.BeginPath();
                    e.Arc(l + i / 2, d, math.max(.6, 1.2 * o), 0, 7);
                    e.Fill();
                }
        }

        // HTML: j2 fechado, com os pontos em px da arte.
        private static void Path(IArtCanvas e, IReadOnlyList<double2> pts, double o)
        {
            e.MoveTo(pts[0].x * o, pts[0].y * o);
            for (var t = 1; t < pts.Count; t++) e.LineTo(pts[t].x * o, pts[t].y * o);
            e.ClosePath();
        }

        // HTML: _1, a caixa da região.
        private static (double x, double y, double w, double h) Bounds(IReadOnlyList<double2> pts)
        {
            double a = double.PositiveInfinity, b = double.PositiveInfinity;
            double c = double.NegativeInfinity, d = double.NegativeInfinity;
            foreach (var p in pts)
            {
                if (p.x < a) a = p.x;
                if (p.y < b) b = p.y;
                if (p.x > c) c = p.x;
                if (p.y > d) d = p.y;
            }
            return (a, b, c - a, d - b);
        }

        /// <summary>
        /// O eixo principal da região (HTML: w8, ângulo pela covariância) e a extensão dela ao longo do eixo (a0–a1)
        /// e de través (b0–b1, HTML: C8), a partir do centroide; desenha em coordenadas (ao longo, de través).
        /// </summary>
        private readonly struct Axis
        {
            private readonly double2 _center;
            private readonly double _cos, _sin, _o;

            public Axis(IReadOnlyList<double2> pts, double o)
            {
                _center = Polygons.Centroid(pts);
                _o = o;
                double sxx = 0, syy = 0, sxy = 0;
                foreach (var p in pts)
                {
                    sxx += (p.x - _center.x) * (p.x - _center.x);
                    syy += (p.y - _center.y) * (p.y - _center.y);
                    sxy += (p.x - _center.x) * (p.y - _center.y);
                }
                var angle = .5 * Math.Atan2(2 * sxy, sxx - syy);
                _cos = Math.Cos(angle);
                _sin = Math.Sin(angle);
                double a0 = double.PositiveInfinity, a1 = double.NegativeInfinity;
                double b0 = double.PositiveInfinity, b1 = double.NegativeInfinity;
                foreach (var p in pts)
                {
                    var h = (p.x - _center.x) * _cos + (p.y - _center.y) * _sin;
                    var g = -(p.x - _center.x) * _sin + (p.y - _center.y) * _cos;
                    a0 = math.min(a0, h);
                    a1 = math.max(a1, h);
                    b0 = math.min(b0, g);
                    b1 = math.max(b1, g);
                }
                A0 = a0;
                A1 = a1;
                HalfWidth = math.max(math.abs(b0), math.abs(b1));
            }

            public double A0 { get; }

            public double A1 { get; }

            /// <summary>A maior distância de través até a borda (max(|b0|, |b1|)).</summary>
            public double HalfWidth { get; }

            private double2 At(double along, double across) => new double2(
                (_center.x + along * _cos - across * _sin) * _o, (_center.y + along * _sin + across * _cos) * _o);

            public void MoveTo(IArtCanvas e, double along, double across)
            {
                var p = At(along, across);
                e.MoveTo(p.x, p.y);
            }

            public void LineTo(IArtCanvas e, double along, double across)
            {
                var p = At(along, across);
                e.LineTo(p.x, p.y);
            }

            public void QuadTo(IArtCanvas e, double cAlong, double cAcross, double along, double across)
            {
                var c = At(cAlong, cAcross);
                var p = At(along, across);
                e.QuadraticCurveTo(c.x, c.y, p.x, p.y);
            }
        }
    }
}
