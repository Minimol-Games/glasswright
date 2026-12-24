using Glasswright.Framework.Input;
using NUnit.Framework;
using UnityEngine;

namespace Glasswright.Framework.Tests
{
    /// <summary>A07 · o arrasto ao longo de uma linha (HTML: GWprojP, n.GWnivel).</summary>
    public sealed class LineDragTests
    {
        [Test]
        public void Along_ProjectsThePointOnTheLine()
        {
            var a = new Vector2(100, 200);
            var b = new Vector2(300, 200);
            Assert.AreEqual(0.5, LineDrag.Along(a, b, new Vector2(200, 260)), 1e-6);
            Assert.AreEqual(1.25, LineDrag.Along(a, b, new Vector2(350, 0)), 1e-6);
            Assert.AreEqual(0, LineDrag.Along(a, a, b));
        }

        [Test]
        public void Offset_BelowAHorizontalLine_IsPositive()
        {
            var a = new Vector2(100, 200);
            var b = new Vector2(300, 200);
            Assert.AreEqual(30, LineDrag.Offset(a, b, new Vector2(250, 170)), 1e-4);
            Assert.AreEqual(-30, LineDrag.Offset(a, b, new Vector2(250, 230)), 1e-4);
        }

        [Test]
        public void Offset_RightOfALineGoingUp_IsPositive()
        {
            Assert.AreEqual(10, LineDrag.Offset(Vector2.zero, new Vector2(0, 100), new Vector2(10, 50)), 1e-4);
        }
    }
}
