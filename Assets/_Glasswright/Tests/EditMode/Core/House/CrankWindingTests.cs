using System;
using Glasswright.Core.House;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C17 · a manivela do gramofone (HTML: prog com hold 1,2, turns 3 e circle).</summary>
    public sealed class CrankWindingTests
    {
        [Test]
        public void Hold_FullTime_Winds()
        {
            var w = new CrankWinding();
            w.Hold(0.6);
            Assert.AreEqual(0.5, w.Progress, 1e-9);
            Assert.IsFalse(w.IsWound);
            w.Hold(0.7);
            Assert.IsTrue(w.IsWound);
            Assert.AreEqual(3, w.Rotation, 1e-9, "três voltas");
        }

        [Test]
        public void Turn_ThreeCircles_WindsInEitherDirection()
        {
            foreach (var side in new[] { 1, -1 })
            {
                var w = new CrankWinding();
                for (var i = 0; i < 35; i++) w.Turn(side * Math.PI / 6);
                Assert.IsFalse(w.IsWound);
                w.Turn(side * Math.PI / 6 + side * 1e-6);
                Assert.IsTrue(w.IsWound);
            }
        }

        [Test]
        public void Turn_AcrossTheHalfTurn_CountsTheShortWay()
        {
            var w = new CrankWinding();
            w.Turn(2 * Math.PI - 0.1);
            Assert.AreEqual(0.1 / (6 * Math.PI), w.Progress, 1e-9);
        }
    }
}
