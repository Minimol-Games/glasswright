using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D06 · o desenho da solda (HTML: desenhar, _gwGota, _gwPo e _gwMedidor do GWSoldaInstall, _desenharBase,
    /// _desenharFerro e _vapor) contra o golden
    /// bench-solder-art.json: a solda real do HTML dirigida por roteiros e desenhada, depois de cada passo, num contexto
    /// 2D falso que grava cada fill e stroke. Aqui os mesmos roteiros vão pela <see cref="TableSolder"/> e cada forma do
    /// <see cref="SolderArt"/> é conferida, na mesma ordem.
    /// </summary>
    public sealed class SolderArtTests
    {
        private const double Tolerance = 1e-5;

        // A matriz do golden vem arredondada a 1e-6; multiplicada por até 80 px, a forma transformada anda até ~1e-4.
        private const double TransformTolerance = 1e-3;

        private static JObject GoldenFile => Golden.File("bench-solder-art");

        public static IEnumerable<TestCaseData> Cases() =>
            ((JArray)GoldenFile["cases"]!).Select(c =>
                new TestCaseData((string)c["name"]).SetName("Draw_" + (string)c["name"] + "_MatchesHtml"));

        [TestCaseSource(nameof(Cases))]
        public void Draw(string name)
        {
            var c = (JObject)((JArray)GoldenFile["cases"]!).First(t => (string)t["name"] == name);
            var dt = (double)GoldenFile["dt"]!;
            var plan = SolderJoints.Plan(HtmlWindows.Get((string)c["window"]), (int)c["pieces"]!, (bool)c["short"]!);
            var solder = new TableSolder(plan, (string)c["mode"] == "automatica", (bool)c["click"]!,
                (bool)c["tutorial"]!, GestureTime.Normal);
            var reduced = (bool)c["reduced"]!;
            var shapes = new List<CanvasShape>();
            var points = new List<double2>();
            var steps = (JArray)c["steps"]!;
            for (var i = 0; i < steps.Count; i++)
            {
                var s = (JObject)steps[i];
                switch ((string)s["op"])
                {
                    case "move":
                        solder.Move(new double2((double)s["x"]!, (double)s["y"]!));
                        break;
                    case "down":
                        solder.Press(new double2((double)s["x"]!, (double)s["y"]!));
                        break;
                    case "up":
                        solder.Release();
                        break;
                    default:
                        for (var k = 0; k < (int)s["n"]!; k++) solder.Update(dt);
                        break;
                }

                SolderArt.Draw(solder, reduced, shapes, points);
                var draw = (JArray)s["draw"]!;
                var at = $"passo {i} ({s["op"]})";
                Assert.AreEqual(draw.Count, shapes.Count, at + " formas: " + string.Join(" | ", shapes.Select(x => x.ToString())));
                for (var k = 0; k < draw.Count; k++) Check((JArray)draw[k], shapes[k], points, $"{at} forma {k}");
            }
        }

        private static void Near(double expected, double actual, string what) =>
            Assert.AreEqual(expected, actual, Tolerance, what);

        private static void Check(JArray e, CanvasShape a, List<double2> points, string at)
        {
            Assert.AreEqual((string)e[0] == "s", a.Stroke, at + " fill/stroke");
            Assert.AreEqual((int)e[1]! == 1, a.Lighter, at + " lighter");
            Near((double)e[2]!, a.Alpha, at + " alfa");
            Near((double)e[3]!, a.Stroke ? a.LineWidth : 0, at + " largura");

            var p = (JArray)e[4]!;
            if ((string)p[0] == "c")
            {
                Assert.IsFalse(a.Paint.IsGradient, at + " cor");
                CheckColor(p, 1, a.Paint.Color, at + " cor");
            }
            else
            {
                Assert.IsTrue(a.Paint.IsGradient, at + " gradiente");
                Near((double)p[1]!, a.Paint.Center0.x, at + " x0");
                Near((double)p[2]!, a.Paint.Center0.y, at + " y0");
                Near((double)p[3]!, a.Paint.Radius0, at + " r0");
                Near((double)p[4]!, a.Paint.Center1.x, at + " x1");
                Near((double)p[5]!, a.Paint.Center1.y, at + " y1");
                Near((double)p[6]!, a.Paint.Radius1, at + " r1");
                Assert.AreEqual(p.Count - 7, a.Paint.StopCount, at + " paradas");
                for (var k = 0; k < a.Paint.StopCount; k++)
                {
                    var st = (JArray)p[7 + k];
                    var stop = a.Paint.Stop(k);
                    Near((double)st[0]!, stop.Offset, $"{at} parada {k}");
                    CheckColor(st, 1, stop.Color, $"{at} parada {k}");
                }
            }

            var path = (JArray)e[5]!;
            var seg = (JArray)path[0];
            // A transformação do canvas (translate e rotate): os pontos do golden são locais.
            var m = e.Count > 6 ? ((JArray)e[6]!).Select(x => (double)x!).ToArray() : new double[] { 1, 0, 0, 1, 0, 0 };
            double2 World(double x, double y) => new double2(m[0] * x + m[2] * y + m[4], m[1] * x + m[3] * y + m[5]);
            void NearT(double expected, double actual, string what) =>
                Assert.AreEqual(expected, actual, TransformTolerance, what);
            switch ((string)seg[0])
            {
                case "rrect":
                {
                    Assert.AreEqual(CanvasShapeKind.RoundRect, a.Kind, at + " tipo");
                    double x = (double)seg[1]!, y = (double)seg[2]!, w = (double)seg[3]!, h = (double)seg[4]!;
                    var c = World(x + w / 2, y + h / 2);
                    NearT(c.x, a.Center.x, at + " cx");
                    NearT(c.y, a.Center.y, at + " cy");
                    Near(w / 2, a.Radii.x, at + " meia largura");
                    Near(h / 2, a.Radii.y, at + " meia altura");
                    Near((double)seg[5]!, a.CornerRadius, at + " canto");
                    NearT(math.atan2(m[1], m[0]), a.Rotation, at + " rotação");
                    break;
                }
                case "move" when path.Count != 2 || (string)path[1][0] == "close":
                {
                    Assert.AreEqual(CanvasShapeKind.Path, a.Kind, at + " tipo");
                    var closed = (string)path[path.Count - 1][0] == "close";
                    Assert.AreEqual(closed, a.Closed, at + " fechada");
                    var n = path.Count - (closed ? 1 : 0);
                    Assert.AreEqual(n, a.PointCount, at + " pontos");
                    for (var k = 0; k < n; k++)
                    {
                        var q = World((double)path[k][1]!, (double)path[k][2]!);
                        NearT(q.x, points[a.PointStart + k].x, $"{at} ponto {k} x");
                        NearT(q.y, points[a.PointStart + k].y, $"{at} ponto {k} y");
                    }
                    break;
                }
                case "arc":
                    Assert.AreEqual(CanvasShapeKind.Arc, a.Kind, at + " tipo");
                    Near((double)seg[1]!, a.Center.x, at + " x");
                    Near((double)seg[2]!, a.Center.y, at + " y");
                    Near((double)seg[3]!, a.Radii.x, at + " r");
                    Near((double)seg[4]!, a.Angles.x, at + " a0");
                    Near((double)seg[5]!, a.Angles.y, at + " a1");
                    break;
                case "ellipse":
                    Assert.AreEqual(CanvasShapeKind.Ellipse, a.Kind, at + " tipo");
                    Near((double)seg[1]!, a.Center.x, at + " x");
                    Near((double)seg[2]!, a.Center.y, at + " y");
                    Near((double)seg[3]!, a.Radii.x, at + " rx");
                    Near((double)seg[4]!, a.Radii.y, at + " ry");
                    Near((double)seg[5]!, a.Rotation, at + " rot");
                    Near((double)seg[6]!, a.Angles.x, at + " a0");
                    Near((double)seg[7]!, a.Angles.y, at + " a1");
                    break;
                default:
                    Assert.AreEqual(CanvasShapeKind.Line, a.Kind, at + " tipo");
                    var to = (JArray)path[1];
                    Near((double)seg[1]!, a.Center.x, at + " x0");
                    Near((double)seg[2]!, a.Center.y, at + " y0");
                    Near((double)to[1]!, a.End.x, at + " x1");
                    Near((double)to[2]!, a.End.y, at + " y1");
                    break;
            }
        }

        private static void CheckColor(JArray e, int i, ArtColor c, string at)
        {
            Near((double)e[i]!, c.R, at + " r");
            Near((double)e[i + 1]!, c.G, at + " g");
            Near((double)e[i + 2]!, c.B, at + " b");
            Near((double)e[i + 3]!, c.A, at + " a");
        }
    }
}
