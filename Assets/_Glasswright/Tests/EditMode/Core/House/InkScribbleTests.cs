using Glasswright.Core.House;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C01 · a letra rabiscada das fichas guardadas. HTML: Ri.</summary>
    public sealed class InkScribbleTests
    {
        [Test]
        public void Line_MatchesTheHtml()
        {
            // Ri(n, 0, 0, 136, 2, 3) no console do HTML.
            var words = InkScribble.Line(new double2(0, 0), 136, 2, 3);
            Assert.AreEqual(2, words.Count);
            Assert.AreEqual(14, words[0].Count + words[1].Count);
            Assert.AreEqual(7.668689986282579, words[0][1].x, 1e-9);
            Assert.AreEqual(-1.986882716049383, words[0][1].y, 1e-9);
            Assert.AreEqual(136, words[1][5].x, 1e-9);
            Assert.AreEqual(-0.4497685185185184, words[1][5].y, 1e-9);
        }

        [Test]
        public void Line_StaysInsideTheWidth()
        {
            for (var seed = 1; seed < 8; seed++)
                foreach (var word in InkScribble.Line(new double2(18, 60), 92, seed, 3))
                    foreach (var p in word)
                    {
                        Assert.LessOrEqual(p.x, 110);
                        Assert.LessOrEqual(math.abs(p.y - 60), 3);
                    }
        }
    }
}
