using Glasswright.Core.House;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C05 · a poeira na luz. HTML: bh e xf.</summary>
    public sealed class DustMotesTests
    {
        private static readonly double3 Light = math.normalize(new double3(0.2, -0.4, 0.9));

        private static DustMotes Shop(double lowest = -100) =>
            new DustMotes(300, new double2(2.34, 2.76), 8, 0.05, new double2(0.06, 0.05), lowest, 7);

        [Test]
        public void At_StaysInsideTheBeam()
        {
            var dust = Shop();
            for (var i = 0; i < dust.Count; i++)
                foreach (var t in new[] { 0.0, 13, 400, 5000 })
                {
                    var p = dust.At(i, Light, t);
                    var along = p.z / Light.z;
                    Assert.That(along, Is.InRange(0, 8), "o caminho recomeça no fim (HTML: % t)");
                    var start = p - Light * along;
                    Assert.That(math.abs(start.x), Is.LessThanOrEqualTo(1.17 + 0.06 + 1e-9));
                    Assert.That(math.abs(start.y), Is.LessThanOrEqualTo(1.38 + 0.05 + 1e-9));
                }
        }

        [Test]
        public void At_DriftsAlongTheLight_EachGrainAtItsOwnPace()
        {
            var dust = Shop();
            double slowest = 99, fastest = 0;
            for (var i = 0; i < dust.Count; i++)
            {
                var walked = (dust.At(i, Light, 1) - dust.At(i, Light, 0)).z / Light.z;
                if (walked < 0) continue; // recomeçou
                slowest = math.min(slowest, walked);
                fastest = math.max(fastest, walked);
            }
            Assert.That(slowest, Is.InRange(0.05 * 0.3, 0.05 * 0.4), "HTML: 0,3 + Math.random()");
            Assert.That(fastest, Is.InRange(0.05 * 1.2, 0.05 * 1.3));
        }

        [Test]
        public void At_NeverGoesBelowTheFloor()
        {
            var dust = Shop(-2.2);
            var lowest = 0.0;
            for (var i = 0; i < dust.Count; i++) lowest = math.min(lowest, dust.At(i, Light, 60).y);
            Assert.AreEqual(-2.2, lowest, 1e-9, "HTML: Math.max(0.03, …)");
        }
    }
}
