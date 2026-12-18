using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D04 · a peça assentando depois do encaixe (HTML: atualizar com settle, _desenharPeca com settle): o puxão do
    /// lugar onde soltou até o alvo em ,12 s (k = t²), o ângulo indo à volta inteira, o contato no fim do puxão e o
    /// quique de ,2 s (escala 1 − ,02 · sen(π · t)); o atraso da cascata do bloco conta antes.
    /// </summary>
    public sealed class BenchTableSettleTests
    {
        private const double Tolerance = 1e-9;

        private static (BenchTable table, TablePiece piece) Upright(bool reduced = false)
        {
            var glass = HtmlWindows.Get("V07");
            var table = new BenchTable(glass, CutGenerator.Generate(glass, CutKind.Classic, 48),
                new TableSetup { Seed = 11, Rotation = false, Flips = false, ReducedMotion = reduced });
            return (table, table.Pieces.First(p => table.CanPlace(p)));
        }

        [Test]
        public void SettleOf_Snapped_PullsFromTheDropWithTSquaredThenBouncesAndEnds()
        {
            var (table, p) = Upright();
            var from = p.Target + new double2(15, -10);
            table.MoveTo(p, from);
            Assert.IsTrue(table.TrySnap(p));
            var contacts = 0;
            table.SettleContact += x => contacts += x == p ? 1 : 0;

            var s = table.SettleOf(p);
            Assert.AreEqual(from, s.Position, "começa onde soltou");
            Assert.AreEqual(1, s.Scale);

            Assert.IsTrue(table.AdvanceSettle(.06));
            s = table.SettleOf(p);
            AssertClose(from + (p.Target - from) * .25, s.Position);
            Assert.AreEqual(0, contacts);

            table.AdvanceSettle(.06);
            Assert.AreEqual(1, contacts, "HTML: contato no fim do puxão");
            s = table.SettleOf(p);
            AssertClose(p.Target, s.Position);
            Assert.AreEqual(1, s.Scale, Tolerance, "o quique começa depois do puxão");

            table.AdvanceSettle(.1);
            s = table.SettleOf(p);
            Assert.AreEqual(1 - .02, s.Scale, Tolerance, "HTML: g = 1 − ,02 · sen(π · ,5)");

            table.AdvanceSettle(.1);
            Assert.IsTrue(p.Settle.HasValue, "dura ,321 s");
            table.AdvanceSettle(.002);
            Assert.IsFalse(p.Settle.HasValue, "acabou");
            Assert.AreEqual(1, contacts);
            Assert.IsFalse(table.AdvanceSettle(.016), "nada assentando");
        }

        [Test]
        public void SettleOf_TurnedPiece_AngleGoesToTheNearestWholeTurn()
        {
            var (table, p) = Upright();
            table.MoveTo(p, p.Target + new double2(5, 0));
            p.Angle = 2 * math.PI_DBL + .3;
            Assert.IsTrue(table.TrySnap(p));
            Assert.AreEqual(2 * math.PI_DBL + .3, table.SettleOf(p).Angle, Tolerance);
            table.AdvanceSettle(.06);
            Assert.AreEqual(2 * math.PI_DBL + .3 * .75, table.SettleOf(p).Angle, Tolerance);
            table.AdvanceSettle(.06);
            Assert.AreEqual(2 * math.PI_DBL, table.SettleOf(p).Angle, Tolerance);
        }

        [Test]
        public void AdvanceSettle_Delay_WaitsAtTheDropBeforePulling()
        {
            // HTML: ftq_cascata, settle.t = −atraso.
            var (table, p) = Upright();
            var from = p.Target + new double2(10, 0);
            table.MoveTo(p, from);
            Assert.IsTrue(table.TrySnap(p));
            p.Settle = new PieceSettle(from, 0, false, .045);
            p.SettleTime = -.045;
            table.AdvanceSettle(.045);
            AssertClose(from, table.SettleOf(p).Position);
            table.AdvanceSettle(.06);
            AssertClose(from + (p.Target - from) * .25, table.SettleOf(p).Position);
        }

        [Test]
        public void AdvanceSettle_ReducedMotion_EndsOnTheFirstFrameWithTheContact()
        {
            var (table, p) = Upright(reduced: true);
            table.MoveTo(p, p.Target + new double2(10, 0));
            Assert.IsTrue(table.TrySnap(p));
            var contacts = 0;
            table.SettleContact += _ => contacts++;
            AssertClose(p.Target, table.SettleOf(p).Position);
            Assert.IsTrue(table.AdvanceSettle(.016));
            Assert.AreEqual(1, contacts);
            Assert.IsFalse(p.Settle.HasValue);
        }

        [Test]
        public void SettleOf_NotSettling_TheTargetUnturnedAtFullSize()
        {
            var (table, p) = Upright();
            var s = table.SettleOf(p);
            Assert.AreEqual(p.Target, s.Position);
            Assert.AreEqual(0, s.Angle);
            Assert.AreEqual(1, s.Scale);
        }

        private static void AssertClose(double2 expected, double2 actual)
        {
            Assert.AreEqual(expected.x, actual.x, Tolerance);
            Assert.AreEqual(expected.y, actual.y, Tolerance);
        }
    }
}
