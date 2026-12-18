using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D04 · os efeitos do encaixe (HTML: fx encaixe, pisca e acende; _desenharFx, _desenharPisca, _ftxAcender).
    /// </summary>
    public sealed class BenchTableSnapEffectsTests
    {
        private const double Tolerance = 1e-9;

        private static BenchTable Table(bool reduced = false)
        {
            var glass = HtmlWindows.Get("V07");
            return new BenchTable(glass, CutGenerator.Generate(glass, CutKind.Classic, 48),
                new TableSetup { Seed = 11, Rotation = false, Flips = false, ReducedMotion = reduced });
        }

        private static TablePiece Snap(BenchTable table, TablePiece p)
        {
            table.MoveTo(p, p.Target + new double2(5, 0));
            Assert.IsTrue(table.TrySnap(p));
            return p;
        }

        [Test]
        public void TrySnap_AddsTheTargetOutline_WaitingEightyMilliseconds()
        {
            var t = Table();
            var p = Snap(t, t.Pieces.First(t.CanPlace));
            var e = t.Effects.Single();
            Assert.AreEqual(SnapEffectKind.Snap, e.Kind);
            Assert.AreSame(p, e.Piece);
            Assert.AreEqual(-.08, e.Time, Tolerance);
            Assert.AreEqual(.6, e.Duration, Tolerance);
            Assert.IsFalse(e.Started);
        }

        [Test]
        public void PlaceDirect_AddsTheOutlineAtOnceForSevenTenths()
        {
            var t = Table();
            var p = t.Pieces.First(t.CanPlace);
            t.PlaceDirect(p);
            var e = t.Effects.Single();
            Assert.AreEqual(0, e.Time, Tolerance);
            Assert.AreEqual(.7, e.Duration, Tolerance);
        }

        [Test]
        public void Contact_FlashesAndLightsThePieceThenUpToFourNearestPlacedNeighboursInCascade()
        {
            var t = Table();
            var first = t.Pieces.First(t.CanPlace);
            // As vizinhas: encaixadas e paradas antes.
            foreach (var q in t.Pieces.Where(q => q != first && t.CanPlace(q)).Take(12).ToList()) t.PlaceDirect(q);
            t.AdvanceSettle(1);
            t.AdvanceSnapEffects(1);
            Assert.AreEqual(0, t.Effects.Count);

            Snap(t, first);
            t.AdvanceSettle(.12);
            var flash = t.Effects.Single(e => e.Kind == SnapEffectKind.Flash);
            Assert.AreSame(first, flash.Piece);
            Assert.AreEqual(.32, flash.Duration, Tolerance);
            var lights = t.Effects.Where(e => e.Kind == SnapEffectKind.Light).ToList();
            Assert.AreSame(first, lights[0].Piece);
            Assert.AreEqual(.4, lights[0].Duration, Tolerance);
            Assert.AreEqual(.35, lights[0].Alpha, Tolerance);

            var b = first.Shape.RawBounds;
            var reach = (math.max(b.z, b.w) * t.BoardScale + 8) * 1.7;
            var expected = t.Pieces.Where(n => n != first && n.Placed && !n.Settle.HasValue
                    && math.distance(n.Target, first.Target) < reach)
                .OrderBy(n => math.distance(n.Target, first.Target)).Take(4).ToList();
            Assert.Greater(expected.Count, 0, "o teste precisa de vizinhas");
            CollectionAssert.AreEqual(expected, lights.Skip(1).Select(e => e.Piece).ToList());
            for (var k = 1; k < lights.Count; k++)
            {
                Assert.AreEqual(-.04 * k, lights[k].Time, Tolerance);
                Assert.AreEqual(.32, lights[k].Duration, Tolerance);
                Assert.AreEqual(.16, lights[k].Alpha, Tolerance);
            }
        }

        [Test]
        public void AdvanceSnapEffects_MovesTimeAndDropsTheFinished()
        {
            var t = Table();
            Snap(t, t.Pieces.First(t.CanPlace));
            Assert.IsTrue(t.AdvanceSnapEffects(.3));
            Assert.AreEqual(.22, t.Effects.Single().Time, Tolerance);
            t.AdvanceSnapEffects(.38);
            Assert.AreEqual(0, t.Effects.Count, "acabou em ,6 s");
            Assert.IsFalse(t.AdvanceSnapEffects(.016));
        }

        [Test]
        public void Effect_OutlineFlashAndLightCurves()
        {
            var snap = new SnapEffect(SnapEffectKind.Snap, null, .15, .6);
            Assert.AreEqual(.75 * .55, snap.OutlineAlpha, Tolerance, "HTML: (1 − r) · ,55");
            Assert.AreEqual(2 + 4 * .75, snap.OutlineWidth, Tolerance, "HTML: 2 + 4(1 − r)");

            var flash = new SnapEffect(SnapEffectKind.Flash, null, .08, .32);
            var s = math.sin(math.PI_DBL * .4) * (1 - .1);
            Assert.AreEqual(s, flash.FlashStrength, Tolerance, "HTML: sen(π · min(1, 1,6r)) · (1 − ,4r)");
            Assert.AreEqual(.55 * s, flash.OutlineAlpha, Tolerance);
            Assert.AreEqual(3 + 7 * .25, flash.OutlineWidth, Tolerance);
            Assert.AreEqual(.16 * s, flash.FlashFillAlpha, Tolerance);
            Assert.AreEqual(0, new SnapEffect(SnapEffectKind.Flash, null, .2, .32).FlashStrength, 1e-12,
                "passou de 1/1,6: apagado");

            var light = new SnapEffect(SnapEffectKind.Light, null, .1, .4, .35);
            Assert.AreEqual(.35 * .75 * .75, light.LightAlpha, Tolerance, "HTML: a · (1 − r)²");
        }

        [Test]
        public void Contact_ReducedMotion_FlashesOnTheFirstFrame()
        {
            var t = Table(reduced: true);
            Snap(t, t.Pieces.First(t.CanPlace));
            t.AdvanceSettle(.016);
            Assert.IsTrue(t.Effects.Any(e => e.Kind == SnapEffectKind.Flash));
        }
    }
}
