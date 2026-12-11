using System.Collections.Generic;
using Glasswright.Core.Bench.Cutting;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D02 · o desenho da mesa de corte (HTML: gw10_mesaCorte, desenhar e desenharFundo), em px lógicos de 1920 × 1080:
    /// o fundo de madeira, a esteira de feltro com a grade, a estante e a caixa dos montes; a folha da cor da vez com os
    /// moldes de papel (ou riscados), os buracos dos que caíram, o risco das canetas com o cortador de roda, as peças
    /// caindo nos montes e a barra de quanto rende; as 3 folhas da estante; os montes. Os textos e botões são elementos
    /// por cima (<see cref="CuttingTableView"/>). As folhas são de cor lisa: a textura de vidro (HTML: Ei num vitral
    /// falso) fica para depois (Docs/desvios.md).
    /// </summary>
    [UxmlElement]
    public sealed partial class CuttingTableCanvas : VisualElement
    {
        private static readonly double4 Sheet = SheetLayout.Sheet;

        private readonly List<Vector2> _points = new List<Vector2>();

        public CuttingTableCanvas()
        {
            generateVisualContent += Draw;
        }

        /// <summary>A mesa desenhada; null não desenha nada.</summary>
        internal CuttingTable Table { get; set; }

        internal CuttingArt Art { get; set; }

        /// <summary>A folha da estante sob o ponteiro (HTML: st.hover "op" + j), ou −1.</summary>
        internal int HoverSheet { get; set; } = -1;

        /// <summary>
        /// A cor do último texto da lista de cores, que o HTML deixa no fillStyle e usa nos buracos dos moldes que
        /// caíram (HTML: c.fill(caminho) sem fillStyle).
        /// </summary>
        internal Color HoleColor { get; set; } = new Color(243 / 255f, 234 / 255f, 216 / 255f, .6f);

        /// <summary>A cor da folha <paramref name="option"/> para a família (HTML: textura(fm, oi)).</summary>
        internal static Color SheetColor(CuttingArt art, ColorFamily family, int option) =>
            Parse(SheetOptions.Color(art.Color(family), option, family));

        private void Draw(MeshGenerationContext mgc)
        {
            var p = mgc.painter2D;
            Background(p);
            var table = Table;
            if (table == null || Art == null) return;
            var family = table.Family;
            var layout = table.Layout(family);
            if (table.Phase != CuttingPhase.Done)
            {
                SheetOnMat(p, table, family, layout);
                Rack(p, table, family);
            }
            Piles(p, table);
        }

        // HTML: desenharFundo.
        private void Background(Painter2D p)
        {
            // O gradiente #4A3426 → #2E2018 de cima para baixo, em faixas de 12 px.
            Color top = Parse("#4A3426"), bottom = Parse("#2E2018");
            for (var y = 0; y < 1080; y += 12)
                Rect(p, 0, y, 1920, 12, Color.Lerp(top, bottom, (y + 6) / 1080f));
            Color dark = new Color(0, 0, 0, .08f), light = Parse("#C89A6A", .08f);
            for (var i = 0; i < 40; i++) Rect(p, 0, i * 27 + i * 37 % 11, 1920, 1 + i % 3, i % 2 == 1 ? dark : light);
            // a esteira de corte (feltro verde-escuro, grade)
            RoundRect(p, 460, 140, 980, 640, 18);
            p.fillColor = Parse("#2F3B33");
            p.Fill();
            p.strokeColor = new Color(200 / 255f, 220 / 255f, 200 / 255f, .08f);
            p.lineWidth = 1;
            for (var x = 480; x < 1440; x += 40) Line(p, x, 140, x, 780);
            for (var y = 160; y < 780; y += 40) Line(p, 460, y, 1440, y);
            // a estante à direita
            RoundRect(p, 1470, 140, 410, 640, 14);
            p.fillColor = Parse("#3B2A1F");
            p.Fill();
            p.strokeColor = new Color(1, 220 / 255f, 170 / 255f, .12f);
            p.Stroke();
            Rect(p, 1470, 700, 410, 16, Parse("#2A1C14"));
            Rect(p, 1470, 700, 410, 2, new Color(1, 220 / 255f, 170 / 255f, .1f));
            // a caixa dos montes embaixo
            RoundRect(p, 460, 830, 980, 190, 16);
            p.fillColor = new Color(20 / 255f, 12 / 255f, 8 / 255f, .35f);
            p.Fill();
        }

        // HTML: a folha na esteira, o risco da roda, as peças caindo e quanto da folha vai.
        private void SheetOnMat(Painter2D p, CuttingTable table, ColorFamily family, SheetLayout layout)
        {
            var color = SheetColor(Art, family, table.Chosen(family));
            Rect(p, Sheet.x, Sheet.y, Sheet.z, Sheet.w, color);
            Rect(p, Sheet.x, Sheet.y, Sheet.z, Sheet.w * .5, new Color(1, 1, 1, .06f));
            var breaking = table.Phase == CuttingPhase.Breaking;
            for (var j = 0; j < layout.Spots.Count; j++)
            {
                var spot = layout.Spots[j];
                var fell = breaking && j < table.Falls.Count && table.Falls[j] > 0;
                Pattern(p, spot, layout.Scale, double2.zero, 1, double2.zero);
                if (fell)
                {
                    p.fillColor = HoleColor;
                    p.Fill();
                }
                else if (table.Phase == CuttingPhase.Choose)
                {
                    p.fillColor = new Color(246 / 255f, 238 / 255f, 220 / 255f, .86f);
                    p.Fill();
                    p.strokeColor = new Color(60 / 255f, 44 / 255f, 34 / 255f, .75f);
                    p.lineWidth = 1.4f;
                    p.Stroke();
                }
                else
                {
                    p.strokeColor = new Color(1, 1, 1, .5f);
                    p.lineWidth = 1.2f;
                    p.Stroke();
                }
            }
            if (table.Phase == CuttingPhase.Scoring || table.Phase == CuttingPhase.Scored) Pens(p, table, layout);
            if (breaking) Falls(p, table, layout, color);
            // quanto da folha vai
            var by = Sheet.y + Sheet.w + 22;
            RoundRect(p, Sheet.x + 140, by + 2, 560, 18, 9);
            p.fillColor = new Color(243 / 255f, 234 / 255f, 216 / 255f, .15f);
            p.Fill();
            RoundRect(p, Sheet.x + 140, by + 2, 560 * math.min(1, layout.Usage), 18, 9);
            p.fillColor = Parse("#D9A847");
            p.Fill();
        }

        // HTML: o risco da roda: cada caneta anda pelo contorno dos seus moldes, e o cortador vai na ponta.
        private void Pens(Painter2D p, CuttingTable table, SheetLayout layout)
        {
            var u = table.ScoreProgress;
            for (var pen = 0; pen < table.Pens; pen++)
            {
                var total = 0.0;
                for (var j = pen; j < layout.Spots.Count; j += table.Pens)
                    foreach (var e in Art.OutlineOf(layout.Spots[j].Pattern.Piece))
                        total += e.Length * layout.Scale;
                double limit = total * u, done = 0;
                double2? tip = null;
                p.strokeColor = new Color(1, 1, 250 / 255f, .95f);
                p.lineWidth = 1.6f;
                p.lineCap = LineCap.Round;
                p.BeginPath();
                for (var j = pen; j < layout.Spots.Count && done < limit; j += table.Pens)
                {
                    var spot = layout.Spots[j];
                    foreach (var e in Art.OutlineOf(spot.Pattern.Piece))
                    {
                        if (done >= limit) break;
                        double2 a = OnSheet(spot, layout.Scale, e.From), b = OnSheet(spot, layout.Scale, e.To);
                        var length = math.distance(a, b);
                        var t = length > 0 ? math.min(1, (limit - done) / length) : 1;
                        var end = a + (b - a) * t;
                        p.MoveTo(V(a));
                        p.LineTo(V(end));
                        tip = end;
                        done += length;
                    }
                }
                p.Stroke();
                p.lineCap = LineCap.Butt;
                if (tip is { } at && table.Phase == CuttingPhase.Scoring) Cutter(p, at);
            }
        }

        // HTML: o cortador de roda, girado −,6 rad na ponta do risco.
        private void Cutter(Painter2D p, double2 at)
        {
            const double angle = -.6;
            RotatedRect(p, at, angle, -5, -78, 10, 62, Parse("#7A5A3A"));
            RotatedRect(p, at, angle, -6, -18, 12, 14, Parse("#B9B9C2"));
            p.BeginPath();
            p.Arc(V(at), 6, 0, 360);
            p.fillColor = Parse("#D8D8E0");
            p.Fill();
            p.strokeColor = Parse("#55555E");
            p.lineWidth = 1.5f;
            p.Stroke();
        }

        // HTML: as peças caindo nos montes.
        private void Falls(Painter2D p, CuttingTable table, SheetLayout layout, Color color)
        {
            var pile = CuttingTable.PileCenter(table.Current, table.Families.Count);
            for (var j = 0; j < layout.Spots.Count && j < table.Falls.Count; j++)
            {
                var t = table.Falls[j];
                if (t <= 0) continue;
                var spot = layout.Spots[j];
                var u = math.min(1, t / table.FallDuration);
                var from = new double2(Sheet.x + spot.X + spot.Width / 2, Sheet.y + spot.Y + spot.Height / 2);
                var (center, scale) = CuttingTable.FallPoint(u, from, pile);
                Pattern(p, spot, layout.Scale, from, scale, center);
                p.fillColor = color;
                p.Fill();
                p.strokeColor = new Color(1, 1, 1, .55f);
                p.lineWidth = 2;
                p.Stroke();
            }
        }

        // HTML: a estante, as folhas desta cor (rotate((j − 1)·,02) no pé, sobe 14 escolhida e 6 sob o ponteiro).
        private void Rack(Painter2D p, CuttingTable table, ColorFamily family)
        {
            const double w = 108, h = 300, y = 200;
            for (var j = 0; j < SheetOptions.All.Count; j++)
            {
                var x = 1494 + j * 128;
                var chosen = table.Chosen(family) == j;
                var lift = chosen ? -14 : HoverSheet == j ? -6 : 0;
                var pivot = new double2(x + w / 2, y + h);
                var angle = (j - 1) * .02;
                RotatedRect(p, pivot, angle, -w / 2, -h + lift, w, h, SheetColor(Art, family, j));
                RotatedRect(p, pivot, angle, -w / 2 + w * .45, -h + lift, w * .1, h, new Color(1, 1, 1, .18f));
                if (!chosen) continue;
                RotatedPath(p, pivot, angle, -w / 2 + 1.5, -h + lift + 1.5, w - 3, h - 3);
                p.strokeColor = Parse("#F2D08A");
                p.lineWidth = 3;
                p.Stroke();
            }
        }

        // HTML: os montes, até 9 peças por monte, ou o lugar tracejado vazio.
        private void Piles(Painter2D p, CuttingTable table)
        {
            for (var j = 0; j < table.Families.Count; j++)
            {
                var family = table.Families[j];
                var c = CuttingTable.PileCenter(j, table.Families.Count);
                Ellipse(p, c + new double2(0, 30), 62, 16);
                p.fillColor = new Color(0, 0, 0, .25f);
                p.Fill();
                var n = table.Pile(family);
                if (n > 0)
                {
                    var color = SheetColor(Art, family, table.Chosen(family));
                    for (var i = 0; i < math.min(n, 9); i++)
                    {
                        var a = i * 2.4;
                        var at = new double2(c.x + math.cos(a) * (8 + i * 2.5), c.y + 18 - i * 2.2 + math.sin(a) * 4);
                        RotatedRect(p, at, a, -16, -9, 32, 18, color);
                    }
                }
                else
                {
                    DashedEllipse(p, c + new double2(0, 20), 48, 20);
                }
            }
        }

        // O caminho do molde na folha (HTML: caminho), opcionalmente encolhido em volta de from e levado a to.
        private void Pattern(Painter2D p, SheetSpot spot, double scale, double2 from, double shrink, double2 to)
        {
            p.BeginPath();
            foreach (var poly in Art.Polygons(spot.Pattern.Piece))
            {
                for (var i = 0; i < poly.Length; i++)
                {
                    var q = OnSheet(spot, scale, poly[i]);
                    if (shrink != 1 || !to.Equals(double2.zero)) q = to + (q - from) * shrink;
                    if (i == 0) p.MoveTo(V(q));
                    else p.LineTo(V(q));
                }
                p.ClosePath();
            }
        }

        private static double2 OnSheet(SheetSpot spot, double scale, double2 q) =>
            new double2(Sheet.x + spot.X + (q.x - spot.Pattern.Bounds.x) * scale,
                Sheet.y + spot.Y + (q.y - spot.Pattern.Bounds.y) * scale);

        private static void Rect(Painter2D p, double x, double y, double w, double h, Color color)
        {
            p.BeginPath();
            p.MoveTo(new Vector2((float)x, (float)y));
            p.LineTo(new Vector2((float)(x + w), (float)y));
            p.LineTo(new Vector2((float)(x + w), (float)(y + h)));
            p.LineTo(new Vector2((float)x, (float)(y + h)));
            p.ClosePath();
            p.fillColor = color;
            p.Fill();
        }

        private static void RoundRect(Painter2D p, double x, double y, double w, double h, double r)
        {
            r = math.min(r, math.min(w, h) / 2);
            float l = (float)x, t = (float)y, rr = (float)(x + w), b = (float)(y + h), rad = (float)r;
            p.BeginPath();
            p.MoveTo(new Vector2(l + rad, t));
            p.ArcTo(new Vector2(rr, t), new Vector2(rr, b), rad);
            p.ArcTo(new Vector2(rr, b), new Vector2(l, b), rad);
            p.ArcTo(new Vector2(l, b), new Vector2(l, t), rad);
            p.ArcTo(new Vector2(l, t), new Vector2(rr, t), rad);
            p.ClosePath();
        }

        private void RotatedRect(Painter2D p, double2 pivot, double angle, double x, double y, double w, double h,
            Color color)
        {
            RotatedPath(p, pivot, angle, x, y, w, h);
            p.fillColor = color;
            p.Fill();
        }

        private void RotatedPath(Painter2D p, double2 pivot, double angle, double x, double y, double w, double h)
        {
            double c = math.cos(angle), s = math.sin(angle);
            _points.Clear();
            foreach (var q in new[] { new double2(x, y), new double2(x + w, y), new double2(x + w, y + h), new double2(x, y + h) })
                _points.Add(V(pivot + new double2(q.x * c - q.y * s, q.x * s + q.y * c)));
            p.BeginPath();
            p.MoveTo(_points[0]);
            for (var i = 1; i < _points.Count; i++) p.LineTo(_points[i]);
            p.ClosePath();
        }

        private static void Ellipse(Painter2D p, double2 c, double rx, double ry)
        {
            p.BeginPath();
            for (var i = 0; i < 40; i++)
            {
                var a = i / 40.0 * 2 * math.PI_DBL;
                var q = new Vector2((float)(c.x + math.cos(a) * rx), (float)(c.y + math.sin(a) * ry));
                if (i == 0) p.MoveTo(q);
                else p.LineTo(q);
            }
            p.ClosePath();
        }

        // HTML: setLineDash([5, 5]) no lugar vazio do monte.
        private static void DashedEllipse(Painter2D p, double2 c, double rx, double ry)
        {
            p.strokeColor = new Color(243 / 255f, 234 / 255f, 216 / 255f, .25f);
            p.lineWidth = 1;
            p.BeginPath();
            const int steps = 96;
            double walked = 0;
            var prev = new double2(c.x + rx, c.y);
            for (var i = 1; i <= steps; i++)
            {
                var a = i / (double)steps * 2 * math.PI_DBL;
                var q = new double2(c.x + math.cos(a) * rx, c.y + math.sin(a) * ry);
                if (walked % 10 < 5)
                {
                    p.MoveTo(V(prev));
                    p.LineTo(V(q));
                }
                walked += math.distance(prev, q);
                prev = q;
            }
            p.Stroke();
        }

        private static void Line(Painter2D p, double x0, double y0, double x1, double y1)
        {
            p.BeginPath();
            p.MoveTo(new Vector2((float)x0, (float)y0));
            p.LineTo(new Vector2((float)x1, (float)y1));
            p.Stroke();
        }

        private static Vector2 V(double2 v) => new Vector2((float)v.x, (float)v.y);

        internal static Color Parse(string hex, float alpha = 1)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = alpha;
            return c;
        }
    }
}
