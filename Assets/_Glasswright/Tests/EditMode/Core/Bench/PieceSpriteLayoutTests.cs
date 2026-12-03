using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D13 · caixa, escala e tamanho do sprite de cada peça (HTML: a6), contra Tests/Golden/piece-sprites.json.</summary>
    public sealed class PieceSpriteLayoutTests
    {
        private static JObject GoldenFile => Golden.File("piece-sprites");

        private static IEnumerable<string> Cases() => ((JObject)GoldenFile["cases"]!).Properties().Select(p => p.Name);

        public static CutPiece PieceFrom(JToken p) => new CutPiece(((JArray)p["polys"]!).Select(poly =>
        {
            var f = poly.Select(t => (double)t).ToArray();
            return Enumerable.Range(0, f.Length / 2).Select(i => new double2(f[2 * i], f[2 * i + 1])).ToArray();
        }).ToArray());

        [TestCaseSource(nameof(Cases))]
        public void For_EveryPiece_MatchesA6(string name)
        {
            var c = (JObject)GoldenFile["cases"]![name]!;
            var glass = HtmlWindows.Get(name.Split('-')[0]);
            var q = (double)GoldenFile["quality"]!;
            Assert.AreEqual((double)c["scale"]!, PieceSpriteLayout.BoardScale(glass), 1e-12, "escala da mesa");
            var i = 0;
            foreach (var p in (JArray)c["pieces"]!)
            {
                var l = PieceSpriteLayout.For(glass, PieceFrom(p), q);
                var bb = ((JArray)p["bb"]!).Select(t => (double)t).ToArray();
                var where = $"{name} peça {i++}";
                Assert.AreEqual((double)c["k"]!, l.K, 1e-12, where);
                Assert.AreEqual(bb[0], l.X, 1e-9, where);
                Assert.AreEqual(bb[1], l.Y, 1e-9, where);
                Assert.AreEqual(bb[2], l.Width, 1e-9, where);
                Assert.AreEqual(bb[3], l.Height, 1e-9, where);
                Assert.AreEqual((int)p["W"]!, l.PixelWidth, where);
                Assert.AreEqual((int)p["H"]!, l.PixelHeight, where);
                Assert.AreEqual((int)p["blur"]!, l.BackBlur, where + " · desfoque do verso");
            }
        }

        [TestCase(1, 1), TestCase(69, 1), TestCase(209, 1), TestCase(210, 2), TestCase(349, 2), TestCase(350, 3)]
        public void BackBlurFor_SpriteWidth_RoundsLikeTheHtml(int width, int expected) =>
            Assert.AreEqual(expected, PieceSpriteLayout.BackBlurFor(width));

        [Test]
        public void ExternalEdges_LeadCutOfAV10Window_MatchesGw10Bordas()
        {
            var c = (JObject)GoldenFile["cases"]!["V02-chumbo-0"]!;
            var i = 0;
            foreach (var p in (JArray)c["pieces"]!)
                Assert.AreEqual((int)p["edges"]!, PieceSpriteLayout.ExternalEdges(PieceFrom(p)).Count, $"peça {i++}");
        }

        [Test]
        public void ExternalEdges_TwoCellsSharingAnEdge_LeaveTheSharedEdgeOut()
        {
            // Dois quadrados 10×10 lado a lado: a aresta x = 10 é de ambos e fica de fora (6 externas de 8).
            var piece = new CutPiece(new[]
            {
                new[] { new double2(0, 0), new double2(10, 0), new double2(10, 10), new double2(0, 10) },
                new[] { new double2(10, 0), new double2(20, 0), new double2(20, 10), new double2(10, 10) },
            });
            var edges = PieceSpriteLayout.ExternalEdges(piece);
            Assert.AreEqual(6, edges.Count);
            Assert.IsFalse(edges.Any(e => e.a.x == 10 && e.b.x == 10), "a aresta comum não é externa");
        }
    }
}
