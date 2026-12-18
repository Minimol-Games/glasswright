using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · a luz da mesa que acende conforme as peças entram (HTML: progresso, luzMesa no atualizar, e
    /// gw103_janela, que a acende inteira na última peça).
    /// </summary>
    public sealed class BenchTableLightTests
    {
        private static BenchTable Table(bool reducedMotion) =>
            new BenchTable(HtmlWindows.Get("V07"), CutGenerator.Generate(HtmlWindows.Get("V07"), CutKind.Classic, 48),
                new TableSetup { Seed = 11, PieceSeed = 7, ReducedMotion = reducedMotion });

        [Test]
        public void Progress_PlacedOverAll()
        {
            var t = Table(false);
            Assert.AreEqual(0, t.Progress);
            foreach (var p in t.Pieces.Take(12).ToList()) t.PlaceDirect(p);
            Assert.AreEqual(12.0 / t.Pieces.Count, t.Progress, 1e-12);
        }

        [Test]
        public void AdvanceLight_EasesTowardTheProgressAtRateFive_AndSnaps()
        {
            var t = Table(false);
            Assert.AreEqual(0, t.Light, "a mesa começa apagada (HTML: this.luzMesa = 0)");
            foreach (var p in t.Pieces.Take(24).ToList()) t.PlaceDirect(p);
            var r = t.Progress;
            t.AdvanceLight(.1);
            Assert.AreEqual(r * (1 - System.Math.Exp(-.5)), t.Light, 1e-12);
            for (var i = 0; i < 200 && t.Light != r; i++) t.AdvanceLight(1 / 60.0);
            Assert.AreEqual(r, t.Light, "a menos de ,002 encosta no progresso");
        }

        [Test]
        public void AdvanceLight_ReducedMotion_FollowsAtOnce()
        {
            var t = Table(true);
            foreach (var p in t.Pieces.Take(24).ToList()) t.PlaceDirect(p);
            t.AdvanceLight(.01);
            Assert.AreEqual(t.Progress, t.Light);
        }

        [Test]
        public void Complete_LightsTheTableAtOnce()
        {
            var t = Table(false);
            foreach (var p in t.Pieces.ToList()) t.PlaceDirect(p);
            Assert.AreEqual(1, t.Light, "HTML: gw103_janela, v.luzMesa = 1");
        }
    }
}
