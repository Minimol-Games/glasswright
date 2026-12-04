using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D04 · a mesa ao abrir e ao espalhar de novo (HTML: new C7, _inicial, espalhar), contra o golden
    /// bench-scatter.json, e as regras de girar, virar e encaixar (HTML: girar, virar, tentarEncaixe, podeEncaixar,
    /// distEncaixe).
    /// </summary>
    public sealed class BenchTableTests
    {
        private const double Tolerance = 1e-6;

        public static IEnumerable<TestCaseData> ScatterCases() =>
            ((JArray)Golden.File("bench-scatter")["cases"]!).Select(c => new TestCaseData((string)c["name"])
                .SetName("Open_" + (string)c["name"] + "_MatchesHtml"));

        private static JObject Case(string name) =>
            (JObject)((JArray)Golden.File("bench-scatter")["cases"]!).First(c => (string)c["name"] == name);

        private static BenchTable Table(JObject c, out TableCamera camera)
        {
            var o = (JObject)c["options"]!;
            var setup = new TableSetup
            {
                Seed = (uint)c["seed"]!,
                Rotation = (bool)o["rotation"]!,
                Flips = (bool)o["flips"]!,
                ManualSeparation = (bool)o["manual"]!,
                ReducedMotion = (bool)o["reduced"]!,
                Objective = (bool)o["objective"]!,
                Saucer = (bool)o["saucer"]!,
                Reserve = (bool)o["reserve"]!,
            };
            var glass = HtmlWindows.Get((string)c["window"]);
            var kind = (string)c["cut"];
            // HTML: it() corta no tamanho da mesa (a3), com as peças figurativas do padrão.
            var size = BenchSizeRules.TableSize(kind, (int)c["size"]!, false) ?? 0;
            var cut = CutGenerator.Generate(glass, CutKinds.FromHtmlId(kind), size, HtmlFigures.Set);
            var table = new BenchTable(glass, cut, setup);
            camera = new TableCamera { HomeZoom = table.HomeZoom, BigTableZoom = table.BigTableZoom };
            camera.Center(true);
            for (var n = 0; n < (int)c["respread"]!; n++) table.Respread(camera);
            return table;
        }

        private static BenchTable Table(string name) => Table(Case(name), out _);

        [TestCaseSource(nameof(ScatterCases))]
        public void Open(string name)
        {
            var c = Case(name);
            var table = Table(c, out var camera);
            var expected = (JArray)c["pieces"]!;

            Assert.AreEqual(expected.Count, table.Pieces.Count, "peças");
            Assert.AreEqual((double)c["zHome"]!, table.HomeZoom, Tolerance, "zoom de casa");
            var big = c["big"]!.Type == JTokenType.Null ? (double?)null : (double)c["big"]!["zl"]!;
            Assert.AreEqual(big, table.BigTableZoom, "mesa grande");
            var cam = c["cam"]!;
            Assert.AreEqual((double)cam["z"]!, camera.TargetZoom, Tolerance, "câmera z");
            Assert.AreEqual((double)cam["tx"]!, camera.TargetX, Tolerance, "câmera tx");
            Assert.AreEqual((double)cam["ty"]!, camera.TargetY, Tolerance, "câmera ty");

            var felts = (JArray)c["felts"]!;
            Assert.AreEqual(felts.Count, table.Felts.Count, "feltros");
            for (var k = 0; k < felts.Count; k++)
            for (var e = 0; e < 4; e++)
                Assert.AreEqual((double)felts[k][e]!, table.Felts[k][e], Tolerance, $"feltro {k}");

            for (var i = 0; i < expected.Count; i++)
            {
                var row = (JArray)expected[i];
                var p = table.Pieces[i];
                var at = $"peça {i}";
                Assert.AreEqual((double)row[0]!, p.Position.x, Tolerance, at + " x");
                Assert.AreEqual((double)row[1]!, p.Position.y, Tolerance, at + " y");
                Assert.AreEqual((int)row[2]!, p.Rotation, at + " giro");
                Assert.AreEqual((int)row[3]! == 1, p.Back, at + " verso");
                Assert.AreEqual((int)row[4]!, p.Z, at + " z");
                Assert.AreEqual(p.Rotation * math.PI_DBL / 2, p.Angle, 1e-12, at + " ângulo");
                if (row[5]!.Type == JTokenType.Null)
                {
                    Assert.IsNull(p.Move, at + " sem movimento");
                    continue;
                }

                Assert.IsTrue(p.Move.HasValue, at + " com movimento");
                var m = p.Move.Value;
                Assert.AreEqual((double)row[5]!, m.From.x, Tolerance, at + " x0");
                Assert.AreEqual((double)row[6]!, m.From.y, Tolerance, at + " y0");
                Assert.AreEqual((double)row[7]!, m.Delay, Tolerance, at + " atraso");
                Assert.AreEqual((double)row[8]!, m.Duration, Tolerance, at + " duração");
            }
        }

        [Test]
        public void Open_ManualSeparation_PiecesInThePile()
        {
            var table = Table("v04-classico-48-manual");
            Assert.IsTrue(table.ManualPile);
            Assert.IsFalse(table.ExitedBox);
        }

        [Test]
        public void Open_WithoutReducedMotion_PiecesExitTheBox()
        {
            Assert.IsTrue(Table("v04-classico-48-saida").ExitedBox);
            Assert.IsFalse(Table("v04-classico-48").ExitedBox);
        }

        [TestCase(SnapTolerance.Tolerant, 36)]
        [TestCase(SnapTolerance.Normal, 22)]
        [TestCase(SnapTolerance.Exact, 10)]
        public void SnapDistance_ByOption(SnapTolerance tolerance, double expected)
        {
            var glass = HtmlWindows.Get("V04");
            var table = new BenchTable(glass, CutGenerator.Generate(glass, CutKind.Classic, 48),
                new TableSetup { Seed = 11, Snap = tolerance });
            Assert.AreEqual(expected, table.SnapDistance);
        }

        [TestCase(SnapTolerance.Exact, 28)]
        [TestCase(SnapTolerance.Tolerant, 36)]
        public void SnapDistance_V10DesignInLeadCut_AtLeast28(SnapTolerance tolerance, double expected)
        {
            var glass = HtmlWindows.Get("V01");
            Assert.IsTrue(glass.OnePiecePerRegion);
            var table = new BenchTable(glass, CutGenerator.Generate(glass, CutKind.Lead, 48),
                new TableSetup { Seed = 11, Snap = tolerance });
            Assert.AreEqual(expected, table.SnapDistance);
        }

        private static (BenchTable table, TablePiece piece) Upright(string window = "V04",
            CutKind kind = CutKind.Classic, bool reduced = false)
        {
            var glass = HtmlWindows.Get(window);
            var table = new BenchTable(glass, CutGenerator.Generate(glass, kind, 48),
                new TableSetup { Seed = 11, Rotation = false, Flips = false, ReducedMotion = reduced });
            return (table, table.Pieces.First(p => table.CanPlace(p)));
        }

        [Test]
        public void TrySnap_UprightPieceJustInsideTheDistance_SnapsAndSettles()
        {
            var (table, p) = Upright();
            TablePiece snapped = null;
            table.Snapped += x => snapped = x;
            var from = p.Target + new double2(21.9, 0);
            table.MoveTo(p, from);

            Assert.IsTrue(table.TrySnap(p));
            Assert.AreSame(p, snapped);
            Assert.IsTrue(p.Placed);
            Assert.AreEqual(p.Target, p.Position);
            Assert.IsTrue(p.Settle.HasValue);
            Assert.AreEqual(from, p.Settle.Value.From);
            Assert.AreEqual(.12, p.Settle.Value.Pull, 0);
            Assert.AreEqual(.2, p.Settle.Value.Bounce, 0);
            Assert.AreEqual(.321, p.Settle.Value.Duration, 1e-12);
            Assert.IsFalse(table.TrySnap(p), "já encaixada");
        }

        [Test]
        public void TrySnap_ReducedMotion_SettlesAtOnce()
        {
            var (table, p) = Upright(reduced: true);
            table.MoveTo(p, p.Target);
            Assert.IsTrue(table.TrySnap(p));
            Assert.AreEqual(0, p.Settle.Value.Pull);
            Assert.AreEqual(0, p.Settle.Value.Bounce);
        }

        [Test]
        public void TrySnap_AtTheDistance_StaysLoose()
        {
            var (table, p) = Upright();
            table.MoveTo(p, p.Target + new double2(0, 22));
            Assert.IsFalse(table.TrySnap(p));
            Assert.IsFalse(p.Placed);
        }

        [Test]
        public void TrySnap_RotatedOrFlipped_StaysLoose()
        {
            var (table, p) = Upright();
            table.MoveTo(p, p.Target);
            table.Rotate(p);
            Assert.IsFalse(table.TrySnap(p), "girada");
            for (var k = 0; k < 3; k++) table.Rotate(p);
            Assert.AreEqual(0, p.Rotation);
            Assert.AreEqual(2 * math.PI_DBL, p.Angle, 1e-12);
            table.Flip(p);
            Assert.IsFalse(table.TrySnap(p), "virada");
            table.Flip(p);
            Assert.IsTrue(table.TrySnap(p));
            Assert.AreEqual(2 * math.PI_DBL, p.Settle.Value.FinalAngle, 1e-12, "assenta na volta inteira");
            Assert.AreEqual(0, p.Angle);
        }

        [Test]
        public void Rotate_PlacedPiece_DoesNothing()
        {
            var (table, p) = Upright();
            table.MoveTo(p, p.Target);
            table.TrySnap(p);
            table.Rotate(p);
            table.Flip(p);
            Assert.AreEqual(0, p.Rotation);
            Assert.IsFalse(p.Back);
        }

        [Test]
        public void CanPlace_Radial_RingAfterThePreviousOne()
        {
            var (table, _) = Upright("V01", CutKind.Radial);
            var outer = table.Pieces.First(p => p.Shape.Ring == 1);
            Assert.AreEqual(0, table.ActiveRing);
            Assert.IsFalse(table.CanPlace(outer));
            foreach (var p in table.Pieces.Where(p => p.Shape.Ring == 0))
            {
                table.MoveTo(p, p.Target);
                Assert.IsTrue(table.TrySnap(p));
            }

            Assert.AreEqual(1, table.ActiveRing);
            Assert.IsTrue(table.CanPlace(outer));
        }

        [Test]
        public void CanPlace_Structure_GlassAfterTheLeadNetworkAndTheBox()
        {
            var (table, _) = Upright("V05", CutKind.Structure);
            var glass = table.Pieces.First(p => !p.IsLead);
            Assert.IsFalse(table.CanPlace(glass));
            foreach (var p in table.Pieces.Where(p => p.IsLead))
            {
                table.MoveTo(p, p.Target);
                Assert.IsTrue(table.TrySnap(p));
            }

            Assert.IsTrue(table.LeadNetworkComplete);
            Assert.IsFalse(table.CanPlace(glass), "caixa fechada");
            var camera = new TableCamera();
            table.OpenGlassBox(camera);
            Assert.IsTrue(table.CanPlace(glass));
        }

        [Test]
        public void TrySnap_LastPiece_CompletesTheTable()
        {
            var (table, _) = Upright();
            var completed = 0;
            table.Completed += () => completed++;
            foreach (var p in table.Pieces)
            {
                Assert.IsFalse(table.Complete);
                table.MoveTo(p, p.Target);
                Assert.IsTrue(table.TrySnap(p));
            }

            Assert.IsTrue(table.Complete);
            Assert.AreEqual(1, completed);
        }

        [Test]
        public void FinishMotion_ClearsMovesAndSettles()
        {
            var table = Table("v04-classico-48-saida");
            var p = table.Pieces[0];
            Assert.IsTrue(p.Move.HasValue);
            var target = p.Move.Value.To;
            table.FinishMotion();
            Assert.IsNull(p.Move);
            Assert.AreEqual(target, p.Position);
        }
    }
}
