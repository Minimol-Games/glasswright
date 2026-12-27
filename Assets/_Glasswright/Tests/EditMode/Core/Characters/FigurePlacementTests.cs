using Glasswright.Core.Characters;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Characters
{
    /// <summary>F02 · a figura com o pé no chão e o balão preso a ela (HTML: GWFIG.tick).</summary>
    public sealed class FigurePlacementTests
    {
        private static readonly double2 Screen = new double2(1920, 1080);

        [Test]
        public void Figure_StandsOnItsFeet()
        {
            var p = new FigurePlacement(new double2(1580, 920), new double2(1580, 478));
            Assert.AreEqual(500, p.Size.y, 1e-9, "442 de altura × 1000/884");
            Assert.AreEqual(200, p.Size.x, 1e-9);
            Assert.AreEqual(1480, p.Position.x, 1e-9);
            Assert.AreEqual(439, p.Position.y, 1e-9, "920 − 500 × 0,962");
        }

        [Test]
        public void Figure_FarAway_IsNeverShorterThan60()
        {
            var p = new FigurePlacement(new double2(100, 500), new double2(100, 490));
            Assert.AreEqual(60 / 0.884, p.Size.y, 1e-9);
        }

        [Test]
        public void Balloon_WithRoomAbove_SitsOverTheHeadInsideTheScreen()
        {
            var p = new FigurePlacement(new double2(1800, 900), new double2(1800, 500));
            var at = p.Balloon(new double2(500, 150), Screen, out var side, out var tail);
            Assert.AreEqual(BalloonSide.Above, side);
            Assert.AreEqual(new double2(1410, 334), at, "1920 − 500 − 10; 500 − 16 − 150");
            Assert.AreEqual(390, tail, 1e-9, "o bico continua em cima da cabeça");
        }

        [TestCase(600, BalloonSide.Right, 742)]
        [TestCase(1700, BalloonSide.Left, 1058)]
        public void Balloon_WithoutRoomAbove_GoesToTheSideWithSpace(double x, BalloonSide expected, double left)
        {
            var p = new FigurePlacement(new double2(x, 1000), new double2(x, 100));
            var at = p.Balloon(new double2(500, 150), Screen, out var side, out var tail);
            Assert.AreEqual(expected, side);
            Assert.AreEqual(left, at.x, 1e-9);
            Assert.AreEqual(115, at.y, 1e-9, "a altura da boca, 190, menos meio balão");
            Assert.AreEqual(75, tail, 1e-9);
        }
    }
}
