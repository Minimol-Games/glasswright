using System.Collections.Generic;
using Glasswright.Core.House;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// C07 · o vão da janela no cômodo do cliente: a silhueta do vitral (HTML: GWSIL, v.silhueta / W, H) e o anel de
    /// parede em volta do furo (HTML: ff(…, winPath(…)) e winFrame).
    /// </summary>
    public sealed class WindowOpeningTests
    {
        // Um arco como o V02 (520 × 660, arco a partir de y = 260), em pixels com y para baixo e sentido horário na tela.
        private static List<double2> Arch()
        {
            var p = new List<double2> { new double2(0, 660), new double2(0, 260) };
            for (var k = 1; k < 16; k++)
            {
                var a = math.PI_DBL - k * math.PI_DBL / 16;
                p.Add(new double2(260 + 260 * math.cos(a), 260 - 260 * math.sin(a)));
            }
            p.Add(new double2(520, 260));
            p.Add(new double2(520, 660));
            return p;
        }

        private static double Area(IReadOnlyList<double2> p)
        {
            double a = 0;
            for (var i = 0; i < p.Count; i++) a += p[i].x * p[(i + 1) % p.Count].y - p[(i + 1) % p.Count].x * p[i].y;
            return a / 2;
        }

        [Test]
        public void Normalize_PixelSilhouette_IsUnitSquareYUpCounterClockwise()
        {
            var n = WindowOpening.Normalize(Arch(), 520, 660);
            Assert.Greater(Area(n), 0, "anti-horário com y para cima");
            foreach (var q in n)
            {
                Assert.That(q.x, Is.InRange(0, 1));
                Assert.That(q.y, Is.InRange(0, 1));
            }
            Assert.IsTrue(n.Exists(q => math.all(math.abs(q - new double2(0.5, 1)) < 1e-9)), "o topo do arco em cima");
        }

        [Test]
        public void WallRing_AroundTheArch_CoversTheWallMinusTheHole()
        {
            var poly = WindowOpening.Place(WindowOpening.Normalize(Arch(), 520, 660), new double2(-0.55, 0.86), 0.78, 0.99);
            var min = new double2(-3.5, 0);
            var max = new double2(3.5, 3.3);
            var ring = WindowOpening.WallRing(poly, min, max);
            Assert.AreEqual(poly.Count, ring.Inner);
            Assert.AreEqual(0, ring.Triangles.Count % 3);
            double sum = 0;
            for (var t = 0; t < ring.Triangles.Count; t += 3)
            {
                var a = ring.Points[ring.Triangles[t]];
                var b = ring.Points[ring.Triangles[t + 1]];
                var c = ring.Points[ring.Triangles[t + 2]];
                var area = ((b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y)) / 2;
                Assert.GreaterOrEqual(area, -1e-12, "todos os triângulos no mesmo sentido");
                sum += area;
            }
            Assert.AreEqual(7 * 3.3 - Area(poly), sum, 1e-9, "a parede inteira menos o furo");
        }

        [Test]
        public void Place_ScalesTheUnitSilhouette_FromTheSillUp()
        {
            var p = WindowOpening.Place(new[] { new double2(0, 0), new double2(1, 0), new double2(1, 1), new double2(0, 1) },
                new double2(-0.55, 1.05), 0.9, 0.72);
            Assert.AreEqual(-1.0, p[0].x, 1e-12);
            Assert.AreEqual(1.05, p[0].y, 1e-12);
            Assert.AreEqual(-0.1, p[2].x, 1e-12);
            Assert.AreEqual(1.77, p[2].y, 1e-12);
        }
    }
}
