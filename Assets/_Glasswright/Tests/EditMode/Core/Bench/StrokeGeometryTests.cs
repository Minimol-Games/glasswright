using System;
using Glasswright.Core.Bench.Rendering;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D13 · malha dos traços redondos do canvas (chumbo, moldura, grisalha).</summary>
    public sealed class StrokeGeometryTests
    {
        private static readonly double2[] LShape = { new double2(0, 0), new double2(40, 0), new double2(40, 30) };

        [Test]
        public void Capsules_OpenPath_CoversExactlyThePointsWithinHalfWidth()
        {
            var mesh = StrokeGeometry.Capsules(new[] { LShape }, false, 8, 32);
            var rnd = new System.Random(7);
            for (var k = 0; k < 4000; k++)
            {
                var p = new double2(rnd.NextDouble() * 70 - 15, rnd.NextDouble() * 60 - 15);
                var d = DistanceToPath(p, LShape, false);
                // Margem de 0,1 px para o polígono do disco (32 lados, erro de corda < 0,04 com raio 4).
                if (d < 4 - 1e-9) Assert.IsTrue(Covers(mesh, p), $"{p} a {d} do caminho devia estar no traço");
                else if (d > 4.1) Assert.IsFalse(Covers(mesh, p), $"{p} a {d} do caminho devia estar fora");
            }
        }

        [Test]
        public void Capsules_ClosedPath_JoinsTheLastVertexToTheFirst()
        {
            var open = StrokeGeometry.Capsules(new[] { LShape }, false, 4, 16);
            var closed = StrokeGeometry.Capsules(new[] { LShape }, true, 4, 16);
            var onClosingEdge = new double2(20, 15); // no meio de (40, 30)→(0, 0)
            Assert.IsFalse(Covers(open, onClosingEdge));
            Assert.IsTrue(Covers(closed, onClosingEdge));
        }

        [Test]
        public void Capsules_AllTrianglesCounterClockwise()
        {
            var mesh = StrokeGeometry.Capsules(new[] { LShape, new[] { new double2(5, 5) } }, true, 3, 12);
            for (var i = 0; i < mesh.Triangles.Length; i += 3)
                Assert.Greater(Cross(mesh.Vertices[mesh.Triangles[i]], mesh.Vertices[mesh.Triangles[i + 1]],
                    mesh.Vertices[mesh.Triangles[i + 2]]), 0);
        }

        [Test]
        public void Capsules_ZeroWidth_IsEmpty()
        {
            Assert.IsEmpty(StrokeGeometry.Capsules(new[] { LShape }, false, 0, 12).Triangles);
        }

        [Test]
        public void Line_ButtCap_StopsAtTheEnds()
        {
            var mesh = StrokeGeometry.Line(new double2(0, 0), new double2(10, 0), 4);
            Assert.IsTrue(Covers(mesh, new double2(5, 1.9)));
            Assert.IsTrue(Covers(mesh, new double2(.1, -1.9)));
            Assert.IsFalse(Covers(mesh, new double2(-.1, 0)), "sem ponta redonda");
            Assert.IsFalse(Covers(mesh, new double2(10.1, 0)));
            Assert.IsFalse(Covers(mesh, new double2(5, 2.1)));
        }

        [TestCase(4, .05)]
        [TestCase(.5, .05)]
        [TestCase(40, .1)]
        public void SegmentsFor_ChordErrorBelowTheLimit(double radius, double maxError)
        {
            var n = StrokeGeometry.SegmentsFor(radius, maxError);
            Assert.That(n, Is.InRange(6, 64));
            if (n < 64) Assert.LessOrEqual(radius * (1 - Math.Cos(Math.PI / n)), maxError + 1e-12);
        }

        [Test]
        public void Dashes_ClosedSquare_FollowsThePatternAcrossCornersAndTheClosingSide()
        {
            // Perímetro 160 com [12, 7]: traços começam em 0, 19, 38… (9 traços; o último, em 152, vai até 160 e não
            // se junta ao primeiro, como o setLineDash do canvas).
            var square = new[] { new double2(0, 0), new double2(40, 0), new double2(40, 40), new double2(0, 40) };
            var dashes = StrokeGeometry.Dashes(square, true, 12, 7);
            Assert.AreEqual(9, dashes.Count);
            Assert.AreEqual(new[] { new double2(0, 0), new double2(12, 0) }, dashes[0]);
            // 38 → 50 dobra a quina (40, 0).
            Assert.AreEqual(new[] { new double2(38, 0), new double2(40, 0), new double2(40, 10) }, dashes[2]);
            // 152 → 160 é o lado que fecha, de (0, 40) a (0, 0).
            Assert.AreEqual(new[] { new double2(0, 8), new double2(0, 0) }, dashes[8]);
        }

        [Test]
        public void Dashes_OpenPath_StopsAtTheLastPoint()
        {
            var dashes = StrokeGeometry.Dashes(new[] { new double2(0, 0), new double2(30, 0) }, false, 12, 7);
            Assert.AreEqual(2, dashes.Count);
            Assert.AreEqual(new[] { new double2(19, 0), new double2(30, 0) }, dashes[1]);
        }

        [Test]
        public void Polylines_OpenPath_HasButtEndsAndRoundJoins()
        {
            var mesh = StrokeGeometry.Polylines(new[] { LShape }, 8, 32);
            Assert.IsTrue(Covers(mesh, new double2(42.5, -2.5)), "a quina é redonda");
            Assert.IsFalse(Covers(mesh, new double2(-2, 0)), "a ponta de começo é reta");
            Assert.IsFalse(Covers(mesh, new double2(40, 32)), "a ponta de fim é reta");
            Assert.IsTrue(Covers(mesh, new double2(1, 3)));
        }

        private static bool Covers(Glasswright.Core.Bench.Geometry.TriangleMesh mesh, double2 p)
        {
            for (var i = 0; i < mesh.Triangles.Length; i += 3)
            {
                double2 a = mesh.Vertices[mesh.Triangles[i]], b = mesh.Vertices[mesh.Triangles[i + 1]],
                    c = mesh.Vertices[mesh.Triangles[i + 2]];
                if (Cross(a, b, p) >= 0 && Cross(b, c, p) >= 0 && Cross(c, a, p) >= 0) return true;
            }
            return false;
        }

        private static double Cross(double2 a, double2 b, double2 c) =>
            (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        private static double DistanceToPath(double2 p, double2[] path, bool closed)
        {
            var best = double.MaxValue;
            var count = closed ? path.Length : path.Length - 1;
            for (var i = 0; i < count; i++)
            {
                double2 a = path[i], b = path[(i + 1) % path.Length];
                var ab = b - a;
                var t = math.clamp(math.dot(p - a, ab) / math.dot(ab, ab), 0, 1);
                best = math.min(best, math.length(p - (a + t * ab)));
            }
            return best;
        }
    }
}
