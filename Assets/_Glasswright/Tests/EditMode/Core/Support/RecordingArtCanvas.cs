using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Glasswright.Core.Bench.Rendering;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Support
{
    /// <summary>
    /// D13 · canvas de teste que registra as chamadas como o extrator (Tools/extract/extract-window-details.mjs) registra
    /// as do HTML: métodos viram [nome, ...args] e atribuições ["=prop", valor]. Ao receber um gradiente como
    /// preenchimento, registra antes as paradas dele (addColorStop), na ordem em que o HTML as chama.
    /// </summary>
    public sealed class RecordingArtCanvas : IArtCanvas
    {
        private double _lineWidth = 1;

        public List<object[]> Calls { get; } = new List<object[]>();

        public double LineWidth
        {
            get => _lineWidth;
            set
            {
                _lineWidth = value;
                Calls.Add(new object[] { "=lineWidth", value });
            }
        }

        public void SetStroke(ArtColor color) => Calls.Add(new object[] { "=strokeStyle", color });

        public void SetFill(ArtColor color) => Calls.Add(new object[] { "=fillStyle", color });

        public void SetFill(ArtGradient gradient)
        {
            foreach (var s in gradient.Stops) Calls.Add(new object[] { "addColorStop", s.Offset, s.Color });
            Calls.Add(new object[] { "=fillStyle", "gradient" });
        }

        public ArtGradient CreateRadialGradient(double x0, double y0, double r0, double x1, double y1, double r1)
        {
            Record("createRadialGradient", x0, y0, r0, x1, y1, r1);
            return new ArtGradient(new Unity.Mathematics.double2(x0, y0), r0, new Unity.Mathematics.double2(x1, y1), r1);
        }

        public void Save() => Record("save");
        public void Restore() => Record("restore");
        public void Translate(double x, double y) => Record("translate", x, y);
        public void BeginPath() => Record("beginPath");
        public void MoveTo(double x, double y) => Record("moveTo", x, y);
        public void LineTo(double x, double y) => Record("lineTo", x, y);
        public void QuadraticCurveTo(double cx, double cy, double x, double y) => Record("quadraticCurveTo", cx, cy, x, y);

        public void BezierCurveTo(double c1x, double c1y, double c2x, double c2y, double x, double y) =>
            Record("bezierCurveTo", c1x, c1y, c2x, c2y, x, y);

        public void Arc(double x, double y, double radius, double startAngle, double endAngle) =>
            Record("arc", x, y, radius, startAngle, endAngle);

        public void Ellipse(double x, double y, double radiusX, double radiusY, double rotation, double startAngle,
            double endAngle) => Record("ellipse", x, y, radiusX, radiusY, rotation, startAngle, endAngle);

        public void ClosePath() => Record("closePath");
        public void Clip() => Record("clip");
        public void Fill() => Record("fill");
        public void Stroke() => Record("stroke");
        public void FillRect(double x, double y, double width, double height) => Record("fillRect", x, y, width, height);
        public void StrokeRect(double x, double y, double width, double height) => Record("strokeRect", x, y, width, height);

        private void Record(string name, params double[] args) =>
            Calls.Add(new object[] { name }.Concat(args.Cast<object>()).ToArray());

        /// <summary>
        /// Compara com o registro do HTML. Ignora lineCap e lineJoin (o porte só usa "round", como o HTML aqui);
        /// números com tolerância relativa de 1e-9, cores pelos 4 canais.
        /// </summary>
        public void AssertMatches(JArray golden, string label)
        {
            var expected = golden.Cast<JArray>()
                .Where(c => (string)c[0]! != "=lineCap" && (string)c[0]! != "=lineJoin").ToList();
            var n = Math.Min(expected.Count, Calls.Count);
            for (var i = 0; i < n; i++)
            {
                var e = expected[i];
                var a = Calls[i];
                var where = $"{label} · chamada {i}: esperado {e.ToString(Newtonsoft.Json.Formatting.None)}, " +
                    $"veio [{string.Join(",", a.Select(Format))}]";
                Assert.AreEqual((string)e[0]!, a[0], where);
                Assert.AreEqual(e.Count, a.Length, where);
                for (var j = 1; j < e.Count; j++) AssertArg(e[j]!, a[j], where);
            }
            Assert.AreEqual(expected.Count, Calls.Count, $"{label} · número de chamadas");
        }

        private static void AssertArg(JToken expected, object actual, string where)
        {
            switch (actual)
            {
                case double d:
                    var x = (double)expected;
                    Assert.AreEqual(x, d, 1e-9 * Math.Max(1, Math.Abs(x)), where);
                    break;
                case ArtColor c:
                    var g = ParseRgba((string)expected!);
                    Assert.AreEqual(g[0], c.R, 1e-9, where);
                    Assert.AreEqual(g[1], c.G, 1e-9, where);
                    Assert.AreEqual(g[2], c.B, 1e-9, where);
                    Assert.AreEqual(g[3], c.A, 1e-9, where);
                    break;
                default:
                    Assert.AreEqual((string)expected!, actual, where);
                    break;
            }
        }

        private static double[] ParseRgba(string s) => s.Trim().Substring(5).TrimEnd(')').Split(',')
            .Select(p => double.Parse(p, CultureInfo.InvariantCulture)).ToArray();

        private static string Format(object o) => o switch
        {
            double d => d.ToString("R", CultureInfo.InvariantCulture),
            _ => o.ToString(),
        };
    }
}
