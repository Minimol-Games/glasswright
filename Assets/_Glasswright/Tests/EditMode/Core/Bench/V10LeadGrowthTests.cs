using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D13 · o chumbo que se fecha em volta da peça que encaixa na v10 (HTML: gw10_chumbo).</summary>
    public sealed class V10LeadGrowthTests
    {
        private const double Tolerance = 1e-9;

        private static BenchTable Table()
        {
            var glass = HtmlWindows.Get("V07");
            return new BenchTable(glass, CutGenerator.Generate(glass, CutKind.Classic, 48),
                new TableSetup { Seed = 11, Rotation = false, Flips = false });
        }

        [Test]
        public void Advance_FirstCall_PlacedPiecesAreAlreadyGrown()
        {
            var t = Table();
            var p = t.Pieces.First(t.CanPlace);
            t.PlaceDirect(p);
            t.FinishMotion();
            var growth = new V10LeadGrowth();
            growth.Advance(t, .016);
            Assert.IsTrue(growth.Grown(p), "HTML: ini, _g10 = t − 9");
            Assert.IsEmpty(growth.Growing);
        }

        [Test]
        public void Advance_SnappedPiece_StartsAtTheContactAndClosesInFortyTwoHundredths()
        {
            var t = Table();
            var growth = new V10LeadGrowth();
            growth.Advance(t, .016);
            var p = t.Pieces.First(t.CanPlace);
            t.Grab(p, p.Position);
            t.MoveTo(p, p.Target);
            Assert.IsTrue(t.Drop());
            Assert.IsFalse(growth.Advance(t, .016), "ainda no puxão, sem contato");
            Assert.IsEmpty(growth.Growing);
            t.AdvanceSettle(.2);
            Assert.IsTrue(growth.Advance(t, .016));
            Assert.AreEqual(p, growth.Growing.Single());
            Assert.AreEqual(0, growth.Progress(p), Tolerance);
            growth.Advance(t, .21);
            Assert.AreEqual(.5, growth.Progress(p), Tolerance);
            Assert.IsFalse(growth.Grown(p));
            Assert.IsTrue(growth.Advance(t, .21), "acabou de fechar");
            Assert.IsTrue(growth.Grown(p));
            Assert.IsEmpty(growth.Growing);
            Assert.IsFalse(growth.Advance(t, .016));
        }

        [Test]
        public void Curves_MatchHtml()
        {
            Assert.AreEqual(1.25, V10LeadGrowth.WidthFactor(0), Tolerance);
            Assert.AreEqual(1 + .25 * .125, V10LeadGrowth.WidthFactor(.5), Tolerance, "e = 1 − ,5³");
            Assert.AreEqual(.35, V10LeadGrowth.GlowAlpha(0), Tolerance);
            Assert.AreEqual(.175, V10LeadGrowth.GlowAlpha(.5), Tolerance);
            Assert.AreEqual(1, V10LeadGrowth.DashLength(0, 200), Tolerance, "HTML: max(1, L·e)");
            Assert.AreEqual(200 * .875, V10LeadGrowth.DashLength(.5, 200), Tolerance);
        }

        [Test]
        public void Partial_RunsEachClosedPathFromItsStart()
        {
            var square = new[] { new double2(0, 0), new double2(10, 0), new double2(10, 10), new double2(0, 10) };
            var tri = new[] { new double2(20, 0), new double2(23, 0), new double2(20, 4) };
            var paths = new[] { square, tri };
            Assert.AreEqual(40 + 12, V10LeadGrowth.Perimeter(paths), Tolerance);
            var part = V10LeadGrowth.Partial(paths, 15);
            CollectionAssert.AreEqual(new[] { new double2(0, 0), new double2(10, 0), new double2(10, 5) }, part[0]);
            CollectionAssert.AreEqual(new[] { new double2(20, 0), new double2(23, 0), new double2(20, 4),
                new double2(20, 0) }, part[1], "o vão é maior que o contorno: fecha inteiro");
        }
    }
}
