using Glasswright.Core.Bench.Table;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D04, A08 · o cursor virtual do gamepad na mesa (HTML: laço do controle, t1, dc, lc).</summary>
    public sealed class TableCursorTests
    {
        [Test]
        public void Move_StickPastTheDeadZone_MovesOnTheCurveAndShows()
        {
            var c = new TableCursor();
            Assert.IsFalse(c.Visible);
            AssertClose(new double2(960, 540), c.Position);
            Assert.IsTrue(c.Move(new double2(1, 0), .1));
            Assert.IsTrue(c.Visible);
            AssertClose(new double2(960 + 125, 540), c.Position);
            // n = 0,59: ((0,59 − 0,18)/0,82)^1,7 · 1250 px/s, para baixo
            c.Move(new double2(0, .59), .1);
            AssertClose(new double2(1085, 540 + math.pow(.5, 1.7) * 125), c.Position);
        }

        [Test]
        public void Move_InsideTheDeadZone_StaysPut()
        {
            var c = new TableCursor();
            Assert.IsFalse(c.Move(new double2(.1, .1), .1));
            Assert.IsFalse(c.Visible);
            AssertClose(new double2(960, 540), c.Position);
        }

        [Test]
        public void Move_PastTheEdge_StopsAtTheLogicalScreen()
        {
            var c = new TableCursor();
            c.Move(new double2(-1, 1), 2);
            AssertClose(new double2(0, 1080), c.Position);
        }

        [Test]
        public void Attract_IdleNearATarget_PullsTwelveTimesDtTowardsIt()
        {
            var c = new TableCursor();
            c.Move(new double2(1, 0), .1);
            c.Move(double2.zero, .016);
            c.Attract(new[] { new double2(1085 + 40, 540), new double2(1085, 540 + 63) }, .016, false);
            AssertClose(new double2(1085 + 40 * .192, 540), c.Position);
        }

        [Test]
        public void Attract_AfterSixTenthsOfASecondIdle_LetsGo()
        {
            var c = new TableCursor();
            c.Move(new double2(1, 0), .1);
            for (var k = 0; k < 7; k++) c.Move(double2.zero, .1);
            c.Attract(new[] { new double2(1100, 540) }, .1, false);
            AssertClose(new double2(1085, 540), c.Position);
        }

        [Test]
        public void Attract_FarPressedHiddenOrMoving_DoesNothing()
        {
            var c = new TableCursor();
            c.Attract(new[] { new double2(970, 540) }, .1, false);
            AssertClose(new double2(960, 540), c.Position, "escondido");
            c.Move(new double2(1, 0), .1);
            c.Attract(new[] { new double2(1090, 540) }, .1, false);
            AssertClose(new double2(1085, 540), c.Position, "andando");
            c.Move(double2.zero, .01);
            c.Attract(new[] { new double2(1085 + 64, 540) }, .1, false);
            AssertClose(new double2(1085, 540), c.Position, "longe");
            c.Attract(new[] { new double2(1090, 540) }, .1, true);
            AssertClose(new double2(1085, 540), c.Position, "apertado");
        }

        private static void AssertClose(double2 expected, double2 actual, string label = "")
        {
            Assert.AreEqual(expected.x, actual.x, 1e-9, label + " x");
            Assert.AreEqual(expected.y, actual.y, 1e-9, label + " y");
        }
    }
}
