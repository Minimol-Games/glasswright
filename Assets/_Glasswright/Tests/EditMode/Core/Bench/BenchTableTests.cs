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

        // Na grade, as células do canvas do HTML: o antisserrilhado do navegador decide as da borda e uma célula a mais
        // muda o lugar escolhido (Docs/desvios.md, D04). Com elas, a grade bate com o HTML a 1e-6 px.
        private static List<List<int2>> GridMasks(JObject c)
        {
            if (c["gridMasks"] is not JArray masks) return null;
            return masks.Select(m =>
            {
                var flat = ((JArray)m).Select(v => (int)v).ToArray();
                var cells = new List<int2>(flat.Length / 2);
                for (var k = 0; k < flat.Length; k += 2) cells.Add(new int2(flat[k], flat[k + 1]));
                return cells;
            }).ToList();
        }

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
                CameraCorner = (string)o["corner"] switch
                {
                    "inf_dir" => CameraCorner.BottomRight,
                    "inf_esq" => CameraCorner.BottomLeft,
                    "sup_dir" => CameraCorner.TopRight,
                    _ => CameraCorner.None,
                },
                GridMasks = GridMasks(c),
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
        public void Rotate_RaisesRotatedOnlyWhenItTurns()
        {
            var (table, p) = Upright();
            var turned = new List<TablePiece>();
            table.Rotated += turned.Add;
            for (var i = 0; i < 4; i++) table.Rotate(p);
            table.MoveTo(p, p.Target);
            Assert.IsTrue(table.TrySnap(p));
            table.Rotate(p);
            CollectionAssert.AreEqual(new[] { p, p, p, p }, turned, "a encaixada não gira");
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

        /// <summary>Um ponto do desenho da peça levado à mesa como ela está, girada e virada (inverso do contem).</summary>
        private static double2 OnPiece(BenchTable table, TablePiece p, double2 drawing)
        {
            var v = (drawing - p.Shape.Center) * table.BoardScale;
            if (p.Back) v.x = -v.x;
            var a = p.Rotation * math.PI_DBL / 2;
            return p.Position + new double2(v.x * math.cos(a) - v.y * math.sin(a), v.x * math.sin(a) + v.y * math.cos(a));
        }

        private static double2 InsidePoint(TablePiece p)
        {
            var poly = p.Shape.Paths[0];
            // O centroide de um triângulo da borda fica dentro mesmo em peças côncavas.
            for (var k = 1; k + 1 < poly.Length; k++)
            {
                var c = (poly[0] + poly[k] + poly[k + 1]) / 3;
                if (Polygons.Contains(poly, c.x, c.y)) return c;
            }

            Assert.Fail("sem ponto interno");
            return default;
        }

        [TestCase(0, false)]
        [TestCase(1, false)]
        [TestCase(2, true)]
        [TestCase(3, true)]
        public void Contains_RotatedAndFlippedGlass_FollowsThePiece(int quarters, bool back)
        {
            var (table, p) = Upright();
            table.MoveTo(p, new double2(-2000, -2000));
            for (var k = 0; k < quarters; k++) table.Rotate(p);
            if (back) table.Flip(p);
            var inside = InsidePoint(p);
            Assert.IsTrue(table.Contains(p, OnPiece(table, p, inside)));
            Assert.IsFalse(table.Contains(p, OnPiece(table, p, p.Shape.Center + new double2(500, 0))));
            Assert.AreSame(p, table.PieceAt(OnPiece(table, p, inside)));
        }

        [Test]
        public void Contains_LeadStrip_NearTheLinesOrInsideTheHull()
        {
            var (table, _) = Upright("V05", CutKind.Structure);
            var lead = table.Pieces.First(p => p.IsLead);
            var line = lead.Shape.Paths[0];
            var mid = (line[0] + line[1]) / 2;
            Assert.IsTrue(table.Contains(lead, OnPiece(table, lead, mid)));
            Assert.Greater(lead.Shape.HitRadius, 2);
            Assert.IsNotNull(lead.Shape.Hull);
        }

        [Test]
        public void PieceAt_Overlapping_TheTopOneWins()
        {
            var (table, _) = Upright();
            var a = table.Pieces[3];
            var b = table.Pieces[4];
            table.MoveTo(a, new double2(-2000, -2000));
            var at = OnPiece(table, a, InsidePoint(a));
            // b por cima de a, com um ponto interno de b no mesmo lugar
            table.MoveTo(b, b.Position + at - OnPiece(table, b, InsidePoint(b)));
            table.BringToFront(a);
            Assert.AreSame(a, table.PieceAt(at));
            table.BringToFront(b);
            Assert.AreSame(b, table.PieceAt(at));
        }

        [Test]
        public void PieceNear_JustOutside_FindsThePieceWithin14ScreenPixels()
        {
            var (table, p) = Upright();
            table.MoveTo(p, new double2(-2000, -2000));
            // o vértice mais à direita: fora da caixa da peça não há vidro, e logo à esquerda dele há
            var poly = p.Shape.Paths[0];
            var right = poly.Aggregate((l, d) => d.x > l.x ? d : l);
            var edge = OnPiece(table, p, right);
            Assert.IsNull(table.PieceAt(edge + new double2(4, 0)));
            Assert.AreSame(p, table.PieceNear(edge + new double2(4, 0), 1), "7 px para a esquerda");
            Assert.IsNull(table.PieceNear(edge + new double2(30, 0), 1));
            Assert.AreSame(p, table.PieceNear(edge + new double2(20, 0), .5), "14 px de tela com zoom ,5 = 28 px");
        }

        [Test]
        public void GrabDragDrop_NearTheTarget_SnapsTheHeldPiece()
        {
            var (table, p) = Upright();
            var camera = new TableCamera();
            camera.FocusBoard(true);
            table.MoveTo(p, new double2(-2000, -2000));
            var maxZ = table.MaxZ;
            table.Grab(p, new double2(-1990, -2005));
            Assert.AreSame(p, table.Held);
            Assert.IsTrue(p.Held);
            Assert.AreEqual(maxZ + 1, p.Z, "vai para cima");

            table.Drag(p.Target + new double2(10, -5) + new double2(5, 3), camera);
            AssertClose(p.Target + new double2(5, 3), p.Position);
            Assert.IsTrue(table.Drop());
            Assert.IsNull(table.Held);
            Assert.IsFalse(p.Held);
            Assert.IsTrue(p.Placed);
        }

        [Test]
        public void Drag_PointerPastTheScreenEdge_StopsAtTheMargin()
        {
            var (table, p) = Upright();
            var camera = new TableCamera();
            camera.FocusBoard(true);
            table.MoveTo(p, new double2(-2000, -2000));
            table.Grab(p, new double2(-2000, -2000));
            table.Drag(new double2(-400, 2000), camera);
            AssertClose(new double2(120, 1060), p.Position);
            Assert.IsFalse(table.Drop(), "longe do alvo");
            Assert.IsFalse(p.Placed);
        }

        [Test]
        public void CarryHeld_TableScrolled_KeepsTheHeldPieceUnderThePointer()
        {
            // D11 · HTML: ftq_rolarBorda, p2.x −= dx/c.z nas peças arrastadas depois que a câmera andou.
            var (table, p) = Upright();
            table.MoveTo(p, new double2(300, 400));
            table.Grab(p, new double2(300, 400));
            table.CarryHeld(new double2(30, -12), 1.5);
            AssertClose(new double2(300 - 20, 400 + 8), p.Position);
            table.Drop();
            var at = p.Position;
            table.CarryHeld(new double2(30, -12), 1.5);
            AssertClose(at, p.Position);
        }

        private static void AssertClose(double2 expected, double2 actual)
        {
            Assert.AreEqual(expected.x, actual.x, 1e-9);
            Assert.AreEqual(expected.y, actual.y, 1e-9);
        }
    }
}
