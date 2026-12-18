using Glasswright.Core.Bench.Table;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D11 · o mapa da mesa grande (HTML: ftq_mapa): o mundo da mesa grande cabe no canvas de 280 × 180 com 10 de folga;
    /// clicar leva a câmera ao ponto, com os limites.
    /// </summary>
    public sealed class TableMinimapTests
    {
        private const double Tolerance = 1e-9;

        [Test]
        public void Visible_OnlyOnABigTableWhileAssemblingAndNotComplete()
        {
            Assert.IsTrue(TableMinimap.Visible(true, .5, true, false));
            Assert.IsFalse(TableMinimap.Visible(true, null, true, false), "mesa normal");
            Assert.IsFalse(TableMinimap.Visible(false, .5, true, false), "mesas legíveis desligadas");
            Assert.IsFalse(TableMinimap.Visible(true, .5, false, false), "fora do montar");
            Assert.IsFalse(TableMinimap.Visible(true, .5, true, true), "completa");
        }

        [Test]
        public void Fit_HalfZoom_CentersTheWorldInTheCanvas()
        {
            // HTML: ftq_limitesMundo(,5) = x de −960 a 2880, y de −540 a 1620.
            var t = TableMinimap.Fit(.5);
            var k = math.min(260 / 3840.0, 160 / 2160.0);
            Assert.AreEqual(k, t.Scale, Tolerance);
            Assert.AreEqual((280 - 3840 * k) / 2 + 960 * k, t.OffsetX, Tolerance);
            Assert.AreEqual((180 - 2160 * k) / 2 + 540 * k, t.OffsetY, Tolerance);
            var w = t.ToWorld(t.ToMap(new double2(123, 456)));
            Assert.AreEqual(123, w.x, 1e-9);
            Assert.AreEqual(456, w.y, 1e-9);
        }

        [Test]
        public void MapRect_BoardInMapPixels()
        {
            var t = TableMinimap.Fit(.5);
            var r = t.MapRect(TableLayout.Board);
            Assert.AreEqual(t.OffsetX + 560 * t.Scale, r.x, Tolerance);
            Assert.AreEqual(t.OffsetY + 140 * t.Scale, r.y, Tolerance);
            Assert.AreEqual(800 * t.Scale, r.z, Tolerance);
            Assert.AreEqual(800 * t.Scale, r.w, Tolerance);
        }

        [Test]
        public void Glow_GrowsWithTheProgressRoundedToHundredths()
        {
            Assert.AreEqual(0, TableMinimap.Glow(0));
            Assert.AreEqual(.25, TableMinimap.Glow(.001), Tolerance);
            Assert.AreEqual(.5, TableMinimap.Glow(.5), Tolerance);
            Assert.AreEqual(.75, TableMinimap.Glow(1), Tolerance);
            Assert.AreEqual(.42, TableMinimap.Glow(.333), Tolerance);
        }

        [Test]
        public void LookAt_CentersTheTargetOnTheWorldPointWithinTheLimits()
        {
            var cam = new TableCamera { BigTableZoom = .5, HomeZoom = 1 };
            cam.LookAt(new double2(960, 540));
            Assert.AreEqual(0, cam.TargetX, Tolerance);
            Assert.AreEqual(0, cam.TargetY, Tolerance);
            Assert.AreEqual(0, cam.X, Tolerance, "a câmera atual não pula");
            // Longe demais: os limites da mesa grande seguram (x até x1 + 480 − 960 = 2400).
            cam.LookAt(new double2(5000, 540));
            Assert.AreEqual(960 - 2400, cam.TargetX, Tolerance);
        }

        [Test]
        public void Scroll_MovesTargetAndCameraTogetherAndReportsTheMove()
        {
            var cam = new TableCamera { BigTableZoom = .5, HomeZoom = 1 };
            cam.Restore(1, 0, 0);
            var moved = cam.Scroll(new double2(30, -20));
            Assert.AreEqual(new double2(30, -20), moved);
            Assert.AreEqual(30, cam.X, Tolerance);
            Assert.AreEqual(30, cam.TargetX, Tolerance);
            Assert.AreEqual(-20, cam.Y, Tolerance);
            var stuck = cam.Scroll(new double2(1e5, 0));
            Assert.AreEqual(cam.X - 30, stuck.x, Tolerance, "o que os limites deixaram");
        }
    }
}
