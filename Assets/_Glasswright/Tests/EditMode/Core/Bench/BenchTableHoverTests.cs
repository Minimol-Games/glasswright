using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D04 · o pairar e o que desloca a peça no desenho (HTML: o Ftq.porQuadro do pairaT e ftq_desloc): a peça solta sob
    /// o ponteiro sobe 2 px de tela no montar; a peça na mão aperta ,04 por ,06 s ao ser pega e, perto do alvo em que
    /// pode encaixar, é puxada 18% para ele.
    /// </summary>
    public sealed class BenchTableHoverTests
    {
        private const double Tolerance = 1e-12;

        private static BenchTable Table(bool reducedMotion = false) =>
            new BenchTable(HtmlWindows.Get("V07"), CutGenerator.Generate(HtmlWindows.Get("V07"), CutKind.Classic, 48),
                new TableSetup { Seed = 11, PieceSeed = 7, ReducedMotion = reducedMotion });

        private static TablePiece Loose(BenchTable t) =>
            t.Pieces.First(p => !p.Placed && p.Cluster == null && t.PieceAt(p.Position) == p);

        [Test]
        public void AdvanceHover_PieceUnderThePointer_RisesAtNinetyMilliseconds_AndFallsWhenThePointerLeaves()
        {
            var t = Table();
            var cam = new TableCamera();
            var p = Loose(t);
            t.AdvanceHover(.045, cam.WorldToScreen(p.Position), cam, true);
            Assert.AreEqual(.5, p.Hover, Tolerance, "HTML: pairaT += (1 − pairaT) · min(1, dt / ,09)");

            // HTML: o ponteiro só é lido de novo depois de ,05 s e se mexeu.
            var empty = new double2(-500, -500);
            t.AdvanceHover(.01, cam.WorldToScreen(empty), cam, true);
            Assert.AreEqual(.5 + .5 * (.01 / .09), p.Hover, Tolerance, "a ,01 s da leitura, o alvo continua");
            t.AdvanceHover(.06, cam.WorldToScreen(empty + 1), cam, true);
            var h = p.Hover;
            Assert.Less(h, .6);
            for (var i = 0; i < 60; i++) t.AdvanceHover(1 / 60.0, cam.WorldToScreen(empty + 1), cam, true);
            Assert.AreEqual(0, p.Hover, "abaixo de ,005 vai a zero");
        }

        [Test]
        public void AdvanceHover_OutsideTheAssembleOrRightAfterHolding_NoTarget()
        {
            var t = Table();
            var cam = new TableCamera();
            var p = Loose(t);
            t.AdvanceHover(.045, cam.WorldToScreen(p.Position), cam, false);
            Assert.AreEqual(0, p.Hover, "só no montar (HTML: faseAtual === montar)");
            t.AdvanceHover(.045, null, cam, true);
            Assert.AreEqual(0, p.Hover, "sem ponteiro");

            var other = t.Pieces.First(q => q != p && !q.Placed);
            t.Grab(other, other.Position);
            t.AdvanceHover(.01, cam.WorldToScreen(p.Position + 1), cam, true);
            t.Drop();
            t.AdvanceHover(.05, cam.WorldToScreen(p.Position), cam, true);
            Assert.AreEqual(0, p.Hover, "até ,12 s depois de largar, nada paira (HTML: _ftqArrT)");
            t.AdvanceHover(.1, cam.WorldToScreen(p.Position + 2), cam, true);
            Assert.Greater(p.Hover, 0);
        }

        [Test]
        public void DrawOffset_HoveredLoosePiece_TwoScreenPixelsUp()
        {
            var t = Table();
            var cam = new TableCamera();
            var p = Loose(t);
            for (var i = 0; i < 30; i++) t.AdvanceHover(1 / 30.0, cam.WorldToScreen(p.Position), cam, true);
            Assert.AreEqual(1, p.Hover, 1e-6);
            var off = t.DrawOffset(p, 1);
            Assert.AreEqual(0, off.x);
            Assert.AreEqual(-2 * p.Hover, off.y, Tolerance);
            Assert.AreEqual(-2 * p.Hover / .4, t.DrawOffset(p, .2).y, Tolerance, "HTML: 2 · pairaT / max(,4, z)");
            Assert.AreEqual(double2.zero, Table(true).DrawOffset(Loose(Table(true)), 1));
        }

        [Test]
        public void AdvanceLift_Grab_SqueezesForSixtyMilliseconds()
        {
            var t = Table();
            var p = Loose(t);
            t.Grab(p, p.Position);
            t.AdvanceLift(.03);
            Assert.AreEqual(.04 * .5, p.Squash, Tolerance, "HTML: _ftqSq = ,04 · (1 − t / ,06)");
            t.AdvanceLift(.03);
            Assert.AreEqual(0, p.Squash);

            var r = Table(true);
            var q = Loose(r);
            r.Grab(q, q.Position);
            r.AdvanceLift(.01);
            Assert.AreEqual(0, q.Squash, "sem o aperto com movimento reduzido");
        }

        [Test]
        public void AdvanceLift_NearItsTarget_PullsEighteenPercentTowardIt()
        {
            var t = Table();
            var p = t.Pieces.First(x => !x.Placed && x.Rotation % 4 == 0 && !x.Back && t.CanPlace(x));
            t.Grab(p, p.Position);
            p.Position = p.Target + new double2(10, 0);
            t.AdvanceLift(.01);
            Assert.AreEqual(.2, p.Pull, Tolerance, "no 1.º quadro, ,2 (HTML: _ftqPuxT ?? tt2)");
            Assert.AreEqual(-10 * .18 * .2, t.DrawOffset(p, 1).x, Tolerance, "HTML: d += (tx − d) · ,18 · _ftqPux");

            p.Position = p.Target + new double2(400, 0);
            t.AdvanceLift(.01);
            var k = math.min(1, .01 / .08 + .2);
            Assert.AreEqual(.2 * (1 - k), p.Pull, Tolerance, "longe, o puxão some com min(1, dt / ,08 + ,2)");
            t.Drop();
            t.AdvanceLift(.01);
            Assert.AreEqual(0, p.Pull, "solta: sem puxão (HTML: _ftqPux = 0)");
        }
    }
}
