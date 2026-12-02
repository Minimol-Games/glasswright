using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Geometry;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D13 · triangulação das peças para a malha do vidro.</summary>
    public sealed class TriangulatorTests
    {
        [Test]
        public void Triangulate_Square_GivesTwoTriangles()
        {
            var sq = new[] { new double2(0, 0), new double2(10, 0), new double2(10, 10), new double2(0, 10) };
            var t = Triangulator.Triangulate(sq);
            Assert.AreEqual(6, t.Length);
            AssertCovers(sq, t);
        }

        [Test]
        public void Triangulate_ClockwiseConcave_CoversTheArea()
        {
            // L em sentido horário, com um vértice reflexo.
            var l = new[]
            {
                new double2(0, 0), new double2(0, 20), new double2(20, 20), new double2(20, 10),
                new double2(10, 10), new double2(10, 0),
            };
            var t = Triangulator.Triangulate(l);
            Assert.AreEqual(12, t.Length);
            AssertCovers(l, t);
        }

        [Test]
        public void Triangulate_CollinearAndRepeatedPoints_CoversTheArea()
        {
            var p = new[]
            {
                new double2(0, 0), new double2(5, 0), new double2(10, 0), new double2(10, 0), new double2(10, 10),
                new double2(0, 10),
            };
            AssertCovers(p, Triangulator.Triangulate(p));
        }

        [Test]
        public void SplitSelfIntersections_BowTie_GivesTwoLoopsBothFilled()
        {
            // Gravata-borboleta: as arestas 1→2 e 3→0 se cruzam em (5, 5); a fórmula do laço daria área 0.
            var bowTie = new[] { new double2(0, 0), new double2(10, 10), new double2(10, 0), new double2(0, 10) };
            var loops = Triangulator.SplitSelfIntersections(bowTie);
            Assert.AreEqual(2, loops.Count);
            Assert.AreEqual(50, loops.Sum(l => Polygons.Area(l)), 1e-9);
            var mesh = Triangulator.Triangulate(new[] { bowTie });
            Assert.AreEqual(50, MeshArea(mesh.Vertices, mesh.Triangles, out var negative), 1e-9);
            Assert.IsFalse(negative);
        }

        [Test]
        public void SplitSelfIntersections_LoopsTouchingAtAVertex_AreSeparated()
        {
            // Dois triângulos de sentidos opostos que se tocam em (10, 10), como no V07 (peças 48 e 64 do chumbo).
            var pinched = new[]
            {
                new double2(0, 0), new double2(10, 10), new double2(20, 0), new double2(20, 20), new double2(10, 10),
                new double2(0, 20),
            };
            var loops = Triangulator.SplitSelfIntersections(pinched);
            Assert.AreEqual(2, loops.Count);
            var mesh = Triangulator.Triangulate(new[] { pinched });
            Assert.AreEqual(loops.Sum(l => Polygons.Area(l)), MeshArea(mesh.Vertices, mesh.Triangles, out var negative), 1e-9);
            Assert.IsFalse(negative);
        }

        [Test]
        public void SplitSelfIntersections_SimplePolygon_ComesBackWhole()
        {
            var sq = new[] { new double2(0, 0), new double2(10, 0), new double2(10, 10), new double2(0, 10) };
            var loops = Triangulator.SplitSelfIntersections(sq);
            Assert.AreEqual(1, loops.Count);
            Assert.AreSame(sq, loops[0]);
        }

        [Test]
        public void Triangulate_Degenerate_ReturnsNothing()
        {
            Assert.IsEmpty(Triangulator.Triangulate(new[] { new double2(0, 0), new double2(1, 1) }));
            Assert.IsEmpty(Triangulator.Triangulate(new[] { new double2(0, 0), new double2(1, 1), new double2(2, 2) }));
        }

        private static IEnumerable<string> CutCases() => new[] { "classico", "radial", "chumbo", "estrutura" };

        [TestCaseSource(nameof(CutCases))]
        public void Triangulate_EveryGoldenPiece_CoversItsArea(string cut)
        {
            var kind = CutKinds.FromHtmlId(cut);
            var count = 0;
            foreach (var c in GoldenCuts.Cases(cut))
            {
                var glass = HtmlWindows.Get(c.Window);
                IReadOnlyList<CutPiece> pieces = kind switch
                {
                    CutKind.Classic => ClassicCut.Generate(glass, c.Size).Pieces,
                    CutKind.Radial => RadialCut.Generate(glass, c.Size).Pieces,
                    CutKind.Lead => LeadCut.Generate(glass),
                    _ => StructureCut.Generate(glass).Pieces,
                };
                for (var i = 0; i < pieces.Count; i++)
                {
                    var mesh = Triangulator.Triangulate(pieces[i].Polygons);
                    // Área do preenchimento nonzero do canvas: a soma dos laços simples de cada polígono.
                    var expected = pieces[i].Polygons.Sum(p => Triangulator.SplitSelfIntersections(p).Sum(l => Polygons.Area(l)));
                    Assert.AreEqual(expected, MeshArea(mesh.Vertices, mesh.Triangles, out var negative),
                        1e-6 * math.max(1, expected), $"{c} peça {i}: área");
                    Assert.IsFalse(negative, $"{c} peça {i}: triângulo invertido");
                    count++;
                }
            }
            Assert.Greater(count, 0);
        }

        private static void AssertCovers(double2[] poly, int[] tris)
        {
            Assert.AreEqual(0, tris.Length % 3);
            Assert.IsTrue(tris.All(i => i >= 0 && i < poly.Length));
            Assert.AreEqual(Polygons.Area(poly), MeshArea(poly, tris, out var negative), 1e-9);
            Assert.IsFalse(negative);
        }

        private static double MeshArea(double2[] v, int[] t, out bool negative)
        {
            negative = false;
            var sum = 0.0;
            for (var k = 0; k < t.Length; k += 3)
            {
                double2 a = v[t[k]], b = v[t[k + 1]], c = v[t[k + 2]];
                var area = ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) / 2;
                if (area < -1e-9) negative = true;
                sum += Math.Abs(area);
            }
            return sum;
        }
    }
}
