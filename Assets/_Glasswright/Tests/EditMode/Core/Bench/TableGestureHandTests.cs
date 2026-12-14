using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D10 · as mãos dos gestos contra a classe real do HTML (A5: atualizar, ativa, encerrar e o desenhar de cada tipo):
    /// Tests/Golden/bench-gesture-hands.json, gerado por Tools/extract/extract-bench-gesture-hands.mjs.
    /// </summary>
    public sealed class TableGestureHandTests
    {
        private const double Tolerance = 1e-9;

        private static IEnumerable<TestCaseData> Cases() =>
            ((JArray)Golden.File("bench-gesture-hands")["cases"]!).Select(c => new TestCaseData((string)c["name"])
                .SetName("GestureHand_" + (string)c["name"]));

        private static GestureKind Kind(string tipo) => tipo switch
        {
            "limpar" => GestureKind.Clean,
            "varrer" => GestureKind.Sweep,
            "soldar" => GestureKind.Solder,
            _ => GestureKind.Rotate,
        };

        private static GestureTarget Target(JObject c)
        {
            var o = (JObject)c["opts"]!;
            var s = (double)c["s"]!;
            if (o["pts"] is JArray pts)
                return GestureTarget.Path(pts.Select(p => new double2((double)p[0]!, (double)p[1]!)).ToList());
            if (o["peca"] is JObject p)
                return GestureTarget.Piece(new double2((double)p["x"]!, (double)p["y"]!),
                    new double4(0, 0, (double)p["bb"]!["w"]!, (double)p["bb"]!["h"]!),
                    (double?)p["escalaVis"] ?? 1, s);
            return GestureTarget.Path(null);
        }

        [TestCaseSource(nameof(Cases))]
        public void GestureHand_MatchesTheHtml(string name)
        {
            var c = (JObject)((JArray)Golden.File("bench-gesture-hands")["cases"]!).First(x => (string)x["name"] == name);
            var kind = Kind((string)c["tipo"]);
            var radius = (double?)c["opts"]!["raio"] ?? TableCloth.DefaultRadius;
            var hand = new TableGestureHand(kind, radius);
            Assert.AreEqual((double)c["atraso"]!, hand.Delay, "atraso");
            var target = Target(c);
            var shapes = new List<CanvasShape>();
            var points = new List<double2>();
            var k = 0;
            foreach (JObject step in (JArray)c["steps"]!)
            {
                var label = name + " passo " + k++;
                var op = (string)step["op"];
                if (op == "advance") hand.Advance((double)step["dt"]!);
                if (op == "end") hand.End();
                Assert.AreEqual((double)step["parado"]!, hand.Idle, Tolerance, label + " parado");
                Assert.AreEqual((double)step["t"]!, hand.Time, Tolerance, label + " t");
                Assert.AreEqual((bool)step["ativa"]!, hand.Active, label + " ativa");
                Assert.AreEqual((bool)step["encerrada"]!, hand.Ended, label + " encerrada");
                if (op != "draw") continue;
                shapes.Clear();
                points.Clear();
                var pose = hand.Draw((bool)step["reduzido"]!, target, shapes, points);
                CompareDraws(kind, (JArray)step["draws"]!, pose, shapes, points, label);
            }
        }

        private static void CompareDraws(GestureKind kind, JArray draws, GestureHandPose pose, List<CanvasShape> shapes,
            List<double2> points, string label)
        {
            if (draws.Count == 0)
            {
                Assert.IsEmpty(shapes, label + " sem formas");
                Assert.IsFalse(pose.Hand || pose.Label, label + " sem mão");
                return;
            }
            var hand = draws.FirstOrDefault(d => (string)d["kind"] == "hand");
            Assert.AreEqual(hand != null, pose.Hand, label + " mão");
            if (hand != null)
            {
                Assert.AreEqual((double)hand["tx"]!, pose.Origin.x, Tolerance, label + " mão x");
                Assert.AreEqual((double)hand["ty"]!, pose.Origin.y, Tolerance, label + " mão y");
                Assert.AreEqual((double)hand["alpha"]!, pose.Alpha, Tolerance, label + " mão alfa");
                Assert.AreEqual((double)hand["scale"]!, TableGestureHand.HandScale, Tolerance, label + " mão escala");
                AssertColor((string)hand["fillStyle"], TableGestureHand.HandFill, label + " mão preenchimento");
                AssertColor((string)hand["handStroke"], TableGuideHand.HandStroke, label + " mão contorno");
            }
            var first = (JObject)draws[0];
            var path = (JArray)first["path"]!;
            switch (kind)
            {
                case GestureKind.Clean:
                {
                    var arc = (JArray)path[0];
                    var s = shapes.Single();
                    Assert.AreEqual(CanvasShapeKind.Arc, s.Kind, label);
                    Assert.AreEqual((double)arc[1], s.Center.x, Tolerance, label + " círculo x");
                    Assert.AreEqual((double)arc[2], s.Center.y, Tolerance, label + " círculo y");
                    Assert.AreEqual((double)arc[3], s.Radii.x, Tolerance, label + " raio");
                    Assert.AreEqual((double)arc[4], s.Angles.x, Tolerance);
                    Assert.AreEqual((double)arc[5], s.Angles.y, Tolerance);
                    AssertStroke(first, s, label);
                    break;
                }
                case GestureKind.Sweep:
                {
                    var s = shapes.Single();
                    Assert.AreEqual(CanvasShapeKind.Path, s.Kind, label);
                    Assert.AreEqual(2, s.PointCount);
                    AssertPoint(path[0], points[s.PointStart], label + " início");
                    AssertPoint(path[1], points[s.PointStart + 1], label + " fim");
                    AssertStroke(first, s, label);
                    break;
                }
                case GestureKind.Solder:
                {
                    // O canvas recebe a linha quebrada até o ponto da mão; o pontilhado [2, 12] sai do Dash.
                    var n = path.Count - 1;
                    var expected = new List<CanvasShape>();
                    var expectedPoints = new List<double2>();
                    var line = path.Select(p => new double2((double)p[1]!, (double)p[2]!)).ToList();
                    TableGestureHand.Dash(line, n, CanvasPaint.Solid(TableGestureHand.HandFill), 0, 6, expected,
                        expectedPoints);
                    Assert.AreEqual(expected.Count, shapes.Count, label + " traços");
                    CollectionAssert.AreEqual(new[] { 2.0, 12.0 }, ((JArray)first["dash"]!).Select(d => (double)d));
                    for (var i = 0; i < expectedPoints.Count; i++)
                        Assert.AreEqual(0, math.distance(expectedPoints[i], points[i]), 1e-6, label + " ponto " + i);
                    foreach (var s in shapes) AssertStroke(first, s, label);
                    break;
                }
                default:
                {
                    var arc = (JArray)path[0];
                    var s = shapes[0];
                    Assert.AreEqual(CanvasShapeKind.Arc, s.Kind, label);
                    Assert.AreEqual((double)arc[1], s.Center.x, Tolerance, label + " arco x");
                    Assert.AreEqual((double)arc[2], s.Center.y, Tolerance, label + " arco y");
                    Assert.AreEqual((double)arc[3], s.Radii.x, Tolerance, label + " raio");
                    Assert.AreEqual((double)arc[4], s.Angles.x, Tolerance, label + " a0");
                    Assert.AreEqual((double)arc[5], s.Angles.y, Tolerance, label + " a1");
                    AssertStroke(first, s, label);
                    var arrow = (JObject)draws[1];
                    var tri = shapes[1];
                    Assert.AreEqual(3, tri.PointCount, label + " seta");
                    Assert.IsFalse(tri.Stroke);
                    for (var i = 0; i < 3; i++)
                        AssertPoint(((JArray)arrow["path"]!)[i], points[tri.PointStart + i], label + " seta " + i);
                    Assert.AreEqual((double)arrow["alpha"]!, tri.Alpha, Tolerance, label + " seta alfa");
                    AssertColor((string)arrow["style"], tri.Paint.Color, label + " seta cor");
                    var text = draws.First(d => (string)d["kind"] == "text");
                    Assert.IsTrue(pose.Label);
                    Assert.AreEqual((double)text["x"]!, pose.LabelAnchor.x, Tolerance, label + " rótulo x");
                    // HTML: fillText(d, h, g + 1).
                    Assert.AreEqual((double)text["y"]! - 1, pose.LabelAnchor.y, Tolerance, label + " rótulo y");
                    Assert.AreEqual((double)text["alpha"]!, pose.LabelAlpha, Tolerance, label + " rótulo alfa");
                    break;
                }
            }
        }

        private static void AssertStroke(JObject d, CanvasShape s, string label)
        {
            Assert.IsTrue(s.Stroke, label + " traço");
            Assert.AreEqual((double)d["lineWidth"]!, s.LineWidth, Tolerance, label + " largura");
            Assert.AreEqual((double)d["alpha"]!, s.Alpha, Tolerance, label + " alfa");
            AssertColor((string)d["style"], s.Paint.Color, label + " cor");
        }

        private static void AssertPoint(JToken p, double2 actual, string label)
        {
            Assert.AreEqual((double)p[1]!, actual.x, Tolerance, label + " x");
            Assert.AreEqual((double)p[2]!, actual.y, Tolerance, label + " y");
        }

        private static void AssertColor(string css, ArtColor c, string label)
        {
            double r, g, b, a = 1;
            if (css.StartsWith("#"))
            {
                r = int.Parse(css.Substring(1, 2), NumberStyles.HexNumber);
                g = int.Parse(css.Substring(3, 2), NumberStyles.HexNumber);
                b = int.Parse(css.Substring(5, 2), NumberStyles.HexNumber);
            }
            else
            {
                var v = css.Substring(css.IndexOf('(') + 1).TrimEnd(')').Split(',')
                    .Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray();
                (r, g, b, a) = (v[0], v[1], v[2], v[3]);
            }
            Assert.AreEqual(r, c.R, label + " r");
            Assert.AreEqual(g, c.G, label + " g");
            Assert.AreEqual(b, c.B, label + " b");
            Assert.AreEqual(a, c.A, 1e-12, label + " a");
        }

        [Test]
        public void Dash_CountsFromTheStartAndFollowsTheCorners()
        {
            // Um L: 10 px para a direita e 20 px para baixo; traços em [0, 2], [14, 16] (já no segundo trecho, a 4 px
            // da quina) e [28, 30] cortado no fim.
            var pts = new List<double2> { new double2(0, 0), new double2(10, 0), new double2(10, 20) };
            var shapes = new List<CanvasShape>();
            var points = new List<double2>();
            TableGestureHand.Dash(pts, 2, CanvasPaint.Solid(TableGestureHand.HandFill), 1, 6, shapes, points);
            Assert.AreEqual(3, shapes.Count);
            CollectionAssert.AreEqual(new[]
            {
                new double2(0, 0), new double2(2, 0), new double2(10, 4), new double2(10, 6), new double2(10, 18),
                new double2(10, 20),
            }, points);
        }

        [Test]
        public void Dash_OnlyTheStartDrawsNothing()
        {
            var shapes = new List<CanvasShape>();
            TableGestureHand.Dash(new List<double2> { new double2(1, 1) }, 0, default, 1, 6, shapes,
                new List<double2>());
            Assert.IsEmpty(shapes);
        }

        [TestCase(GestureKind.Clean, false, false, true)]
        [TestCase(GestureKind.Clean, true, false, false)]
        [TestCase(GestureKind.Sweep, false, false, true)]
        [TestCase(GestureKind.Solder, true, false, false)]
        [TestCase(GestureKind.Rotate, true, false, true)]
        [TestCase(GestureKind.Rotate, false, true, false)]
        [TestCase(GestureKind.Solder, false, true, false)]
        public void Starts_OnlyOutOfTheFreeTableExceptRotateAndUntilDone(GestureKind kind, bool free, bool done,
            bool expected)
        {
            var s = new GameState();
            if (done) TableGestureHand.MarkDone(s.GestureHandsDone, kind);
            Assert.AreEqual(expected, TableGestureHand.Starts(kind, free, s.GestureHandsDone));
        }

        [Test]
        public void MarkDone_SweepingCountsAsCleaning()
        {
            var s = new GameState();
            TableGestureHand.MarkDone(s.GestureHandsDone, GestureKind.Sweep);
            CollectionAssert.AreEquivalent(new[] { "limpar" }, s.GestureHandsDone);
            Assert.IsFalse(TableGestureHand.Starts(GestureKind.Clean, false, s.GestureHandsDone));
        }

        [Test]
        public void SolderPath_GoesFromTheIronToTheFirstKey()
        {
            var plan = SolderJoints.Plan(HtmlWindows.Get("V01"), 48, true);
            var pts = TableGestureHand.SolderPath(plan);
            Assert.AreEqual(21, pts.Count);
            Assert.AreEqual(TableSolder.IronHome, pts[0]);
            Assert.AreEqual(0, math.distance(plan.Keys[0].Position, pts[20]), 1e-9);
            Assert.AreEqual(0, math.distance((pts[0] + pts[20]) / 2, pts[10]), 1e-9);
        }

        [TestCase(false, false, GestureKind.Clean)]
        [TestCase(true, false, GestureKind.Sweep)]
        [TestCase(false, true, GestureKind.Sweep)]
        public void CleanKind_QuickOrSoftClothSweeps(bool quick, bool soft, GestureKind expected) =>
            Assert.AreEqual(expected, TableGestureHand.CleanKind(quick, soft));
    }
}
