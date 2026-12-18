using Glasswright.Core.Bench.Table;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D11 · a rolagem pela borda da mesa (HTML: ftq_rolarBorda e ftq_setaBorda): a peça arrastada perto da borda da
    /// área útil (G9) leva a câmera, com a velocidade suavizada, e a seta aponta para onde a mesa anda.
    /// </summary>
    public sealed class TableEdgeScrollTests
    {
        private const double Tolerance = 1e-9;

        // HTML: G9() com R.uiK = 1.
        private const double X0 = 150, X1 = 1700, Y0 = 112, Y1 = 1056;

        private static double Ease(double dt, bool pushing) =>
            1 - math.exp(-dt / (pushing ? .05 : .04));

        [Test]
        public void Active_OnlyAssemblingWithLegibleTablesAndABigTableOrZoomedIn()
        {
            Assert.IsTrue(TableEdgeScroll.Active(true, true, .5, 1, 1), "mesa grande");
            Assert.IsTrue(TableEdgeScroll.Active(true, true, null, 1.06, 1), "aproximada além da casa");
            Assert.IsFalse(TableEdgeScroll.Active(true, true, null, 1.05, 1), "só ,05 além da casa");
            Assert.IsFalse(TableEdgeScroll.Active(false, true, .5, 1, 1), "fora do montar");
            Assert.IsFalse(TableEdgeScroll.Active(true, false, .5, 1, 1), "mesas legíveis desligadas");
        }

        [Test]
        public void Step_DragStartedInTheMiddleThenAtTheLeftEdge_PushesTheTableRight()
        {
            var s = new TableEdgeScroll();
            s.Step(.016, true, true, new double2(900, 500));
            var offset = s.Step(.016, true, true, new double2(X0 + 14, 500));
            var f = math.pow((56 - 14) / 56.0, 2);
            var vx = 720 * f * Ease(.016, true);
            Assert.AreEqual(vx, s.Velocity.x, Tolerance);
            Assert.AreEqual(0, s.Velocity.y, Tolerance);
            Assert.AreEqual(vx * .016, offset.x, Tolerance);
        }

        [Test]
        public void Step_DragThatStartsInsideTheZone_WaitsUntilItLeavesIt()
        {
            // HTML: rl2.armado = !zona no começo do arrasto; dentro da faixa só arma depois de sair dela.
            var s = new TableEdgeScroll();
            s.Step(.016, true, true, new double2(X1 - 10, 500));
            Assert.AreEqual(0, s.Velocity.x, Tolerance, "começou na faixa");
            s.Step(.016, true, true, new double2(X1 - 20, Y1 - 5));
            Assert.AreEqual(0, s.Velocity.x, Tolerance, "ainda na faixa");
            s.Step(.016, true, true, new double2(900, 500));
            s.Step(.016, true, true, new double2(X1 - 10, Y1 - 5));
            Assert.Less(s.Velocity.x, 0, "à direita a mesa anda para a esquerda");
            Assert.Less(s.Velocity.y, 0, "embaixo a mesa sobe");
        }

        [Test]
        public void Step_Released_SlowsDownAndStopsUnderTwoPixelsPerSecond()
        {
            var s = new TableEdgeScroll();
            s.Step(.016, true, true, new double2(900, 500));
            for (var i = 0; i < 30; i++) s.Step(.016, true, true, new double2(X0, 500));
            var v = s.Velocity.x;
            Assert.AreEqual(720, v, 1, "perto da velocidade cheia");
            s.Step(.016, true, false, new double2(X0, 500));
            Assert.AreEqual(v * (1 - Ease(.016, false)), s.Velocity.x, Tolerance, "solta: freia com ,04 s");
            for (var i = 0; i < 200; i++) s.Step(.016, true, false, null);
            Assert.AreEqual(0, s.Velocity.x, "parou");
        }

        [Test]
        public void Step_NoDeltaTime_UsesASixtiethOfASecond()
        {
            var s = new TableEdgeScroll();
            s.Step(0, true, true, new double2(900, 500));
            s.Step(0, true, true, new double2(X0, Y0));
            Assert.AreEqual(720 * Ease(.016, true), s.Velocity.x, Tolerance);
            Assert.AreEqual(720 * Ease(.016, true), s.Velocity.y, Tolerance);
        }

        [Test]
        public void Arrow_HiddenUnderFortyAndPointingWhereTheTableGoes()
        {
            var s = new TableEdgeScroll();
            Assert.AreEqual(0, s.Arrow.Opacity, "parada");
            s.Step(.016, true, true, new double2(900, 500));
            for (var i = 0; i < 40; i++) s.Step(.016, true, true, new double2(X0, 500));
            var a = s.Arrow;
            // HTML: ang = atan2(−vy, −vx): a mesa vai para a direita, a seta aponta para a esquerda.
            var vx = s.Velocity.x;
            Assert.AreEqual(math.atan2(-0.0, -vx), a.Angle, Tolerance);
            Assert.AreEqual(math.min(.9, vx / 500), a.Opacity, Tolerance);
            double cx = (X0 + X1) / 2, rx = (X1 - X0) / 2 - 34;
            Assert.AreEqual(cx - rx - 20, a.Left, 1e-6);
            Assert.AreEqual((Y0 + Y1) / 2 - 20, a.Top, 1e-6);
        }

        [Test]
        public void Reset_StopsAtOnce()
        {
            var s = new TableEdgeScroll();
            s.Step(.016, true, true, new double2(900, 500));
            s.Step(.016, true, true, new double2(X0, 500));
            s.Reset();
            Assert.AreEqual(double2.zero, s.Velocity);
        }
    }
}
