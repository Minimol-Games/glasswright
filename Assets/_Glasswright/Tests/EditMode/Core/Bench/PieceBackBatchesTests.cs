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
    /// <summary>D13 · grupos de peças cujo verso pode ser desfocado de uma vez sem uma peça borrar na outra.</summary>
    public sealed class PieceBackBatchesTests
    {
        private static IEnumerable<string> Cases() =>
            ((JObject)Golden.File("piece-sprites")["cases"]!).Properties().Select(p => p.Name);

        [TestCaseSource(nameof(Cases))]
        public void Build_GoldenCase_CoversEveryPieceOnceWithoutOverlap(string name)
        {
            var file = Golden.File("piece-sprites");
            var glass = HtmlWindows.Get(name.Split('-')[0]);
            var pieces = ((JArray)file["cases"]![name]!["pieces"]!).Select(PieceSpriteLayoutTests.PieceFrom).ToList();
            var batches = PieceBackBatches.Build(glass, pieces, (double)file["quality"]!);

            CollectionAssert.AreEquivalent(Enumerable.Range(0, pieces.Count), batches.SelectMany(b => b.Pieces));
            foreach (var b in batches)
                for (var i = 0; i < b.Pieces.Count; i++)
                {
                    Assert.AreEqual(b.Blur, b.Areas[i].Blur, "o desfoque é o mesmo no grupo");
                    for (var j = i + 1; j < b.Pieces.Count; j++)
                        Assert.IsFalse(b.Areas[i].Overlaps(b.Areas[j]), $"peças {b.Pieces[i]} e {b.Pieces[j]}");
                }
            Assert.Less(batches.Count, pieces.Count / 3, "agrupa de verdade");
        }

        [Test]
        public void Build_TwoNeighbours_GoToDifferentBatches()
        {
            var glass = HtmlWindows.Get("V04");
            CutPiece Square(double x) => new CutPiece(new[]
            {
                new[] { new double2(x, 0), new double2(x + 40, 0), new double2(x + 40, 40), new double2(x, 40) },
            });
            var batches = PieceBackBatches.Build(glass, new[] { Square(0), Square(40), Square(400) }, .6);
            Assert.AreEqual(2, batches.Count);
            CollectionAssert.AreEqual(new[] { 0, 2 }, batches[0].Pieces);
            CollectionAssert.AreEqual(new[] { 1 }, batches[1].Pieces);
        }
    }
}
