using Glasswright.Core.Bench.Table;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · a matriz que leva o mundo da mesa ao clip da câmera da Unity: tem de cair no mesmo ponto de tela que a
    /// <see cref="TableCamera.WorldToScreen"/>, com e sem a mesa 3D (o canvas inclinado do HTML vira projeção).
    /// </summary>
    public sealed class TableProjectionTests
    {
        private static readonly double2[] WorldPoints =
        {
            new double2(0, 0), new double2(960, 540), new double2(560, 140), new double2(1360, 940),
            new double2(-300, 1500), new double2(2400.5, -77.25),
        };

        private static double2 ToScreen(double4x4 m, double2 world, out double depth)
        {
            var c = math.mul(m, new double4(world, 0, 1));
            depth = c.z / c.w;
            var ndc = c.xy / c.w;
            return new double2((ndc.x + 1) * TableLayout.ScreenWidth / 2, (1 - ndc.y) * TableLayout.ScreenHeight / 2);
        }

        private static TableCamera Moved(bool tilted)
        {
            var cam = new TableCamera { Tilted = tilted };
            cam.ZoomAt(new double2(1300, 760), 1.7);
            cam.Pan(new double2(-120, 45));
            cam.Update(1, true);
            return cam;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WorldToClip_WorldPoints_LandOnWorldToScreen(bool tilted)
        {
            var cam = Moved(tilted);
            var m = TableProjection.WorldToClip(cam);
            foreach (var w in WorldPoints)
            {
                var expected = cam.WorldToScreen(w);
                var s = ToScreen(m, w, out var depth);
                Assert.AreEqual(expected.x, s.x, 1e-6, $"x de {w}");
                Assert.AreEqual(expected.y, s.y, 1e-6, $"y de {w}");
                Assert.AreEqual(0, depth, 1e-12, $"profundidade de {w}");
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WorldToClip_DepthRange_StaysInsideTheClipVolume(bool tilted)
        {
            // Na mesa 3D o w muda pela altura na tela, então a profundidade só é exata em z = 0; o que importa é que
            // tudo de −DepthRange a +DepthRange fique dentro do volume, na ordem.
            var cam = Moved(tilted);
            var m = TableProjection.WorldToClip(cam);
            foreach (var screen in new[] { new double2(0, 0), new double2(1920, 1080), new double2(960, 540) })
            {
                var w = cam.ScreenToWorld(screen);
                var near = math.mul(m, new double4(w, -TableProjection.DepthRange, 1));
                var far = math.mul(m, new double4(w, TableProjection.DepthRange, 1));
                Assert.Less(math.abs(near.z / near.w), 1, $"{screen}");
                Assert.Less(math.abs(far.z / far.w), 1, $"{screen}");
                Assert.Less(near.z / near.w, far.z / far.w, $"{screen}");
            }
        }

        [Test]
        public void WorldToClip_ScreenCorners_AreTheClipCorners()
        {
            var cam = new TableCamera();
            var m = TableProjection.WorldToClip(cam);
            var c = math.mul(m, new double4(0, 0, 0, 1));
            Assert.AreEqual(new double2(-1, 1), c.xy / c.w);
            c = math.mul(m, new double4(1920, 1080, 0, 1));
            Assert.AreEqual(new double2(1, -1), c.xy / c.w);
        }
    }
}
