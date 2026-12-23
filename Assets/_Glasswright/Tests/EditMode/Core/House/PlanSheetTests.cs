using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.House;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.House
{
    public sealed class PlanSheetTests
    {
        private static readonly double2[] Rect520x660 =
            { new double2(0, 0), new double2(520, 0), new double2(520, 660), new double2(0, 660) };

        [Test]
        public void Layout_TallWindow_FitsTheHeightAndCentres()
        {
            // HTML: gwPlantaSVG, s = min(470/W, 410/H), ox = 150 + (470 − w)/2, oy = 205 + (410 − h)/2.
            var p = new PlanSheet("arco", 520, 660, Rect520x660);
            Assert.AreEqual(410.0 / 660, p.Scale, 1e-9);
            Assert.AreEqual(520 * p.Scale, p.Window.z, 1e-9);
            Assert.AreEqual(410, p.Window.w, 1e-9);
            Assert.AreEqual(150 + (470 - p.Window.z) / 2, p.Window.x, 1e-9);
            Assert.AreEqual(205, p.Window.y, 1e-9);
        }

        [Test]
        public void Wall_IsTheWindowWithSeventyAroundAndSixtyAbove()
        {
            // HTML: wallX = ox − 70, wallY = oy − 60, wallW = w + 140, wallH = h + 110.
            var p = new PlanSheet("arco", 520, 660, Rect520x660);
            Assert.AreEqual(p.Window.x - 70, p.Wall.x, 1e-9);
            Assert.AreEqual(p.Window.y - 60, p.Wall.y, 1e-9);
            Assert.AreEqual(p.Window.z + 140, p.Wall.z, 1e-9);
            Assert.AreEqual(p.Window.w + 110, p.Wall.w, 1e-9);
        }

        [TestCase(520, 660, 78, 99)]
        [TestCase(380, 820, 57, 123)]
        [TestCase(530, 530, 80, 80)]
        public void Centimetres_AreFifteenPercentRoundedLikeJs(double w, double h, int cmW, int cmH)
        {
            // HTML: cmW = Math.round(v.W * 0.15), cmH = Math.round(v.H * 0.15); 530 × 0,15 = 79,5 sobe para 80.
            var p = new PlanSheet("arco", w, h, Rect520x660);
            Assert.AreEqual(cmW, p.WidthCm);
            Assert.AreEqual(cmH, p.HeightCm);
        }

        [TestCase("oculo", true)]
        [TestCase("rosacea_pequena", true)]
        [TestCase("arco", false)]
        [TestCase("meia_lua", false)]
        public void Round_IsTheOculusAndTheRose(string shape, bool round)
        {
            // HTML: redondo = /oculo|rosacea/.test(v.forma).
            Assert.AreEqual(round, new PlanSheet(shape, 520, 660, Rect520x660).Round);
        }

        [Test]
        public void Hatch_StaysOnTheWallAndOutsideTheWindow()
        {
            // HTML: as linhas a 45° a cada 18 px no clip evenodd da parede menos a silhueta.
            var p = new PlanSheet("arco", 520, 660, Rect520x660);
            var hatch = p.Hatch();
            Assert.Greater(hatch.Length, 40);
            var outline = p.Outline;
            foreach (var seg in hatch)
            {
                var mid = (seg.xy + seg.zw) / 2;
                Assert.IsTrue(mid.x >= p.Wall.x - 1e-6 && mid.x <= p.Wall.x + p.Wall.z + 1e-6, "dentro da parede em x");
                Assert.IsTrue(mid.y >= p.Wall.y - 1e-6 && mid.y <= p.Wall.y + p.Wall.w + 1e-6, "dentro da parede em y");
                Assert.IsFalse(Polygons.Contains(outline, mid.x, mid.y), "fora da janela");
            }
        }
    }
}
