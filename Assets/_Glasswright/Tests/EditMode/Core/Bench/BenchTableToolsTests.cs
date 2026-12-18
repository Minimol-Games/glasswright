using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D08 · as ferramentas da mesa no Core: o filtro "Ver só" (borda, cantos, chumbo), que esmaece e trava as peças
    /// soltas fora dele (HTML: filtro, travada, ar, Oc, _desenharPeca), e o juntar (HTML: juntar, juntarEm, _zonasCam).
    /// </summary>
    public sealed class BenchTableToolsTests
    {
        private static BenchTable Table(string window = "V07", CutKind kind = CutKind.Classic, int size = 48) =>
            new BenchTable(HtmlWindows.Get(window), CutGenerator.Generate(HtmlWindows.Get(window), kind, size),
                new TableSetup { Seed = 11, PieceSeed = 7, ReducedMotion = true });

        [Test]
        public void ToggleFilter_SameTwice_TurnsOff()
        {
            var t = Table();
            t.ToggleFilter(TableFilter.Border);
            Assert.AreEqual(TableFilter.Border, t.Filter);
            t.ToggleFilter(TableFilter.Lead);
            Assert.AreEqual(TableFilter.Lead, t.Filter);
            t.ToggleFilter(TableFilter.Lead);
            Assert.AreEqual(TableFilter.None, t.Filter);
        }

        [Test]
        public void Complete_ClearsTheFilter()
        {
            // D05 · HTML: ns, na última peça: v.filtro = null.
            var t = Table();
            t.ToggleFilter(TableFilter.Lead);
            foreach (var p in t.Pieces.ToList()) t.PlaceDirect(p);
            Assert.IsTrue(t.Complete);
            Assert.AreEqual(TableFilter.None, t.Filter);
        }

        [Test]
        public void CycleBorderFilter_NoneBorderCornersNone()
        {
            var t = Table();
            t.CycleBorderFilter();
            Assert.AreEqual(TableFilter.Border, t.Filter);
            t.CycleBorderFilter();
            Assert.AreEqual(TableFilter.Corners, t.Filter);
            t.CycleBorderFilter();
            Assert.AreEqual(TableFilter.None, t.Filter);
            t.ToggleFilter(TableFilter.Lead);
            t.CycleBorderFilter();
            Assert.AreEqual(TableFilter.Border, t.Filter, "do chumbo o botão vai à borda");
        }

        [Test]
        public void IsCorner_RectangleClassic_TheFourCornerPieces()
        {
            var t = Table();
            var corners = t.Pieces.Where(t.IsCorner).ToList();
            Assert.AreEqual(4, corners.Count);
            Assert.IsTrue(corners.All(p => p.Shape.Border));
        }

        [Test]
        public void IsCorner_RoundWindow_NoCorners()
        {
            // HTML: Oc, o óculo não tem vértice com ângulo menor que 135°.
            var t = Table("V09");
            Assert.IsFalse(t.Pieces.Any(t.IsCorner));
        }

        [Test]
        public void Filter_FadesAndLocksTheLoosePiecesOutsideIt()
        {
            var t = Table();
            var inner = t.Pieces.First(p => !p.Placed && !p.Shape.Border);
            var edge = t.Pieces.First(p => !p.Placed && p.Shape.Border && !t.IsCorner(p));
            var corner = t.Pieces.First(p => !p.Placed && t.IsCorner(p));
            Assert.AreEqual(1, t.PieceFade(inner));
            Assert.IsFalse(t.IsLocked(inner));

            t.ToggleFilter(TableFilter.Border);
            Assert.AreEqual(.25, t.PieceFade(inner));
            Assert.IsTrue(t.IsLocked(inner));
            Assert.AreEqual(1, t.PieceFade(edge));
            Assert.IsFalse(t.IsLocked(edge));

            t.CycleBorderFilter();
            Assert.AreEqual(TableFilter.Corners, t.Filter);
            Assert.AreEqual(.2, t.PieceFade(edge));
            Assert.IsTrue(t.IsLocked(edge));
            Assert.AreEqual(1, t.PieceFade(corner));

            t.ToggleFilter(TableFilter.Lead);
            var light = t.Pieces.First(p => !p.Placed && !p.Shape.HeavyLead);
            var heavy = t.Pieces.First(p => !p.Placed && p.Shape.HeavyLead);
            Assert.AreEqual(.25, t.PieceFade(light));
            Assert.IsTrue(t.IsLocked(light));
            Assert.IsFalse(t.IsLocked(heavy));
        }

        [Test]
        public void Filter_PlacedPiecesAreNeverLocked()
        {
            var t = Table();
            var inner = t.Pieces.First(p => !p.Shape.Border);
            t.PlaceDirect(inner);
            t.ToggleFilter(TableFilter.Border);
            Assert.IsFalse(t.IsLocked(inner));
            Assert.AreEqual(1, t.PieceFade(inner));
        }

        [Test]
        public void PieceAt_SkipsLockedPieces()
        {
            // HTML: pecaEm filtra as travadas.
            var t = Table();
            var inner = t.Pieces.First(p => !p.Placed && !p.Shape.Border);
            var at = inner.Position;
            Assert.AreSame(inner, t.PieceAt(at) ?? inner, "a peça está no ponto");
            t.ToggleFilter(TableFilter.Border);
            Assert.AreNotSame(inner, t.PieceAt(at));
        }

        [Test]
        public void Gather_LoosePiecesGoToTheLargestLeftZone()
        {
            var t = Table();
            var camera = new TableCamera();
            camera.Restore(1, 0, 0);
            var zones = TableScatter.CameraZones(camera, t.Setup, false, false);
            var zone = zones.Where(z => z.Side < 0).OrderByDescending(z => z.Rect.z * z.Rect.w).First().Rect;
            var center = new double2(zone.x + zone.z / 2, zone.y + zone.w / 2);
            var r = math.min(zone.z, zone.w) * .28;
            t.ToggleFilter(TableFilter.Border);
            var locked = t.Pieces.Where(p => !p.Placed && t.IsLocked(p)).ToDictionary(p => p, p => p.Position);
            t.Gather(camera);
            t.FinishMotion();
            foreach (var p in t.Pieces.Where(p => !p.Placed && !t.IsLocked(p)))
            {
                Assert.That(p.Position.x, Is.InRange(center.x - r - 1e-9, center.x + r + 1e-9));
                Assert.That(p.Position.y, Is.InRange(center.y - r * 1.3 - 1e-9, center.y + r * 1.3 + 1e-9));
            }
            foreach (var kv in locked) Assert.AreEqual(kv.Value, kv.Key.Position, "a travada fica");
        }

        [Test]
        public void CameraZones_NothingFree_FallsBackToALeftStrip()
        {
            // HTML: _zonasCam, sem faixa de 60 px sobra a faixa de 300 px à esquerda.
            var t = Table();
            var camera = new TableCamera();
            camera.Restore(camera.MinZoom, 0, 0);
            Assert.IsNotEmpty(TableScatter.CameraZones(camera, t.Setup, false, false));
            camera.Restore(TableCamera.MaxZoom, -1200, -800);
            var zones = TableScatter.CameraZones(camera, t.Setup, false, false);
            Assert.IsNotEmpty(zones);
        }
    }
}
