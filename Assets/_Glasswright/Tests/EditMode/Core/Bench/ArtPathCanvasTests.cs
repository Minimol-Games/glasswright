using System;
using System.Linq;
using Glasswright.Core.Bench.Geometry;
using Glasswright.Core.Bench.Rendering;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D13 · caminhos do canvas virando malhas para a GPU.</summary>
    public sealed class ArtPathCanvasTests
    {
        private static double Area(TriangleMesh m)
        {
            double a = 0;
            for (var i = 0; i < m.Triangles.Length; i += 3)
            {
                double2 p = m.Vertices[m.Triangles[i]], q = m.Vertices[m.Triangles[i + 1]], r = m.Vertices[m.Triangles[i + 2]];
                a += math.abs((q.x - p.x) * (r.y - p.y) - (r.x - p.x) * (q.y - p.y)) / 2;
            }
            return a;
        }

        private static (double2 min, double2 max) Bounds(TriangleMesh m) => (
            new double2(m.Vertices.Min(v => v.x), m.Vertices.Min(v => v.y)),
            new double2(m.Vertices.Max(v => v.x), m.Vertices.Max(v => v.y)));

        [Test]
        public void Fill_FullCircle_HasTheCircleArea()
        {
            var c = new ArtPathCanvas(.05);
            c.BeginPath();
            c.Arc(0, 0, 20, 0, 7); // 7 rad passa de uma volta: vira o círculo inteiro, como no canvas
            c.Fill();
            Assert.AreEqual(1, c.Shapes.Count);
            Assert.AreEqual(Math.PI * 400, Area(c.Shapes[0].Mesh), Math.PI * 400 * .005);
        }

        [Test]
        public void Fill_RotatedEllipse_HasTheEllipseAreaAndRotatedExtent()
        {
            var c = new ArtPathCanvas(.02);
            c.BeginPath();
            c.Ellipse(0, 0, 10, 4, Math.PI / 2, 0, Math.PI * 2);
            c.Fill();
            var m = c.Shapes[0].Mesh;
            Assert.AreEqual(Math.PI * 40, Area(m), Math.PI * 40 * .01);
            var (min, max) = Bounds(m);
            Assert.AreEqual(8, max.x - min.x, .05, "o eixo de 10 girou para o vertical");
            Assert.AreEqual(20, max.y - min.y, .05);
        }

        [Test]
        public void Stroke_Line_CoversTheWidthAndRoundCaps()
        {
            var c = new ArtPathCanvas();
            c.LineWidth = 4;
            c.BeginPath();
            c.MoveTo(0, 0);
            c.LineTo(10, 0);
            c.Stroke();
            // O disco da ponta é circunscrito (StrokeGeometry): passa do raio até o erro de corda (0,1 px) dividido
            // pelo cosseno do meio segmento.
            var (min, max) = Bounds(c.Shapes[0].Mesh);
            Assert.AreEqual(-2, min.x, .15);
            Assert.AreEqual(12, max.x, .15);
            Assert.AreEqual(-2, min.y, .15);
            Assert.AreEqual(2, max.y, .15);
        }

        [Test]
        public void Clip_AppliesUntilRestore()
        {
            var c = new ArtPathCanvas();
            c.Save();
            c.BeginPath();
            c.MoveTo(0, 0);
            c.LineTo(10, 0);
            c.LineTo(10, 10);
            c.ClosePath();
            c.Clip();
            c.FillRect(0, 0, 5, 5);
            c.FillRect(5, 5, 5, 5);
            c.Restore();
            c.FillRect(0, 0, 5, 5);
            Assert.IsNotNull(c.Shapes[0].Clip);
            Assert.AreSame(c.Shapes[0].Clip, c.Shapes[1].Clip, "o mesmo clip vale para as duas pinturas");
            Assert.AreEqual(50, Area(c.Shapes[0].Clip), 1e-9);
            Assert.IsNull(c.Shapes[2].Clip);
        }

        [Test]
        public void Translate_MovesPathsAndGradientsUntilRestore()
        {
            var c = new ArtPathCanvas();
            c.Save();
            c.Translate(100, 50);
            var g = c.CreateRadialGradient(0, 0, 0, 0, 0, 10);
            g.AddColorStop(0, ArtColor.Rgba(255, 0, 0, 1));
            c.SetFill(g);
            c.FillRect(-1, -1, 2, 2);
            c.Restore();
            c.FillRect(-1, -1, 2, 2);
            Assert.AreSame(g, c.Shapes[0].Gradient);
            Assert.AreEqual(new double2(100, 50), g.Center1);
            Assert.AreEqual(new double2(99, 49), Bounds(c.Shapes[0].Mesh).min);
            Assert.AreEqual(new double2(-1, -1), Bounds(c.Shapes[1].Mesh).min);
            Assert.IsNull(c.Shapes[1].Gradient, "o gradiente saiu com o Restore");
        }

        [Test]
        public void Stroke_ColorAndWidthAreTheOnesAtTheCall()
        {
            var c = new ArtPathCanvas();
            c.SetStroke(ArtColor.Rgba(52, 36, 26, .5));
            c.LineWidth = 2;
            c.BeginPath();
            c.MoveTo(0, 0);
            c.LineTo(4, 0);
            c.Stroke();
            c.LineWidth = 6;
            c.Stroke(); // o mesmo caminho, mais largo
            Assert.AreEqual(2, c.Shapes.Count);
            Assert.AreEqual(.5, c.Shapes[0].Color.A);
            Assert.AreEqual(3, Bounds(c.Shapes[1].Mesh).max.y, .1);
        }

        [Test]
        public void QuadraticCurve_PassesThroughTheMidpoint()
        {
            var c = new ArtPathCanvas(.01);
            c.LineWidth = .1;
            c.BeginPath();
            c.MoveTo(0, 0);
            c.QuadraticCurveTo(10, 20, 20, 0);
            c.Stroke();
            // O ponto mais alto da quadrática é (10, 10).
            Assert.AreEqual(10 + .05, Bounds(c.Shapes[0].Mesh).max.y, .02);
        }
    }
}
