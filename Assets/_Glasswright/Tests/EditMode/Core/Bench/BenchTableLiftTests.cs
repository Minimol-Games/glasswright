using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D04 · a peça erguida na mão (HTML: atualizar com arrastando, liftT e tilt; ftxA_back): sobe em ,09 s com um
    /// passo além do alvo e inclina com a velocidade em x, até 2° a 900 px/s.
    /// </summary>
    public sealed class BenchTableLiftTests
    {
        private const double Tolerance = 1e-12;

        private static BenchTable Table(bool reducedMotion) =>
            new BenchTable(HtmlWindows.Get("V07"), CutGenerator.Generate(HtmlWindows.Get("V07"), CutKind.Classic, 48),
                new TableSetup { Seed = 11, PieceSeed = 7, ReducedMotion = reducedMotion });

        [TestCase(0, 0)]
        [TestCase(.5, 1.00625)]
        [TestCase(1, 1)]
        [TestCase(2, 1)]
        public void LiftEase_BackOut(double t, double expected) =>
            Assert.AreEqual(expected, BenchTable.LiftEase(t), Tolerance);

        [Test]
        public void AdvanceLift_HeldPieceRisesInNinetyMilliseconds_AndTiltsWithTheSpeed()
        {
            var t = Table(false);
            var p = t.Pieces.First(x => !x.Placed);
            t.Grab(p, p.Position);
            Assert.AreEqual(0, t.LiftOf(p), Tolerance, "pegou: ainda no chão (HTML: Q7, liftT = 0)");
            t.AdvanceLift(.045);
            Assert.AreEqual(.5, p.LiftTime, Tolerance);
            Assert.AreEqual(BenchTable.LiftEase(.5), t.LiftOf(p), Tolerance);
            Assert.AreEqual(0, p.Tilt, "o primeiro passo só guarda o x (HTML: _px)");

            p.Position += new double2(9, 0);
            t.AdvanceLift(.01);
            // HTML: v = 9 / ,01 = 900 px/s → alvo ,0349; tilt += alvo · min(1, ,01 · 12).
            Assert.AreEqual(.0349 * .12, p.Tilt, Tolerance);
            Assert.AreEqual(p.Tilt, t.TiltOf(p));
            t.AdvanceLift(1);
            Assert.AreEqual(1, p.LiftTime);
            Assert.AreEqual(0, p.Tilt, Tolerance, "parada, a inclinação volta a zero");

            t.Drop();
            t.AdvanceLift(.01);
            Assert.AreEqual(0, p.LiftTime, "solta: volta ao chão (HTML: liftT = 0, tilt = 0)");
            Assert.AreEqual(0, t.LiftOf(p));
        }

        [Test]
        public void AdvanceLift_ReducedMotion_FullyLiftedWithoutTilt()
        {
            var t = Table(true);
            var p = t.Pieces.First(x => !x.Placed);
            t.Grab(p, p.Position);
            Assert.AreEqual(1, t.LiftOf(p), "HTML: ftxK = 1 com movimento reduzido");
            t.AdvanceLift(.01);
            p.Position += new double2(9, 0);
            t.AdvanceLift(.01);
            Assert.AreEqual(0, p.Tilt);
            Assert.AreEqual(0, t.TiltOf(p));
        }
    }
}
