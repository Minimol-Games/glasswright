using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D04 · o afundar da peça solta sem encaixar e o respirar da peça limpa de vez (HTML: solto, respira e o g de
    /// _desenharPeca).
    /// </summary>
    public sealed class BenchTablePopTests
    {
        private const double Tolerance = 1e-9;

        private static BenchTable Table(bool reduced = false)
        {
            var glass = HtmlWindows.Get("V07");
            return new BenchTable(glass, CutGenerator.Generate(glass, CutKind.Classic, 48),
                new TableSetup { Seed = 11, Rotation = false, Flips = false, ReducedMotion = reduced });
        }

        private static TablePiece DropAway(BenchTable t)
        {
            var p = t.Pieces.First(q => !q.Placed && q.Cluster == null);
            t.Grab(p, p.Position);
            t.MoveTo(p, new double2(300, 400));
            Assert.IsFalse(t.Drop());
            return p;
        }

        [Test]
        public void Drop_WithoutSnapping_SinksTwoPercentOverTwelveHundredths()
        {
            var t = Table();
            var p = DropAway(t);
            Assert.AreEqual(1, t.PopOf(p), Tolerance, "sen(0)");
            Assert.IsTrue(t.AdvancePop(.06));
            Assert.AreEqual(1 - .02, t.PopOf(p), Tolerance, "HTML: 1 − ,02 · sen(π · ,5)");
            t.AdvancePop(.06);
            Assert.AreEqual(1, t.PopOf(p), Tolerance, "acabou em ,12 s");
            Assert.IsFalse(t.AdvancePop(.016));
        }

        [Test]
        public void Drop_Snapping_DoesNotSink()
        {
            var t = Table();
            var p = t.Pieces.First(t.CanPlace);
            t.Grab(p, p.Position);
            t.MoveTo(p, p.Target);
            Assert.IsTrue(t.Drop());
            Assert.IsFalse(t.AdvancePop(.016));
        }

        [Test]
        public void CleanedPiece_BreathesFivePercentOverTwoTenths()
        {
            var t = Table();
            var p = t.Pieces.First();
            p.Dirt = new DirtMask(Enumerable.Repeat(true, DirtMask.Side * DirtMask.Side).ToArray(), 1, DirtKind.Soot);
            new TableCloth(t).Clean(p);
            t.AdvancePop(.1);
            Assert.AreEqual(1.05, t.PopOf(p), Tolerance, "HTML: 1 + ,05 · sen(π · ,5)");
            t.AdvancePop(.1);
            Assert.AreEqual(1, t.PopOf(p), Tolerance);
        }

        [Test]
        public void PopOf_ReducedMotion_StaysWhole()
        {
            var t = Table(reduced: true);
            var p = DropAway(t);
            t.AdvancePop(.06);
            Assert.AreEqual(1, t.PopOf(p), Tolerance);
        }
    }
}
