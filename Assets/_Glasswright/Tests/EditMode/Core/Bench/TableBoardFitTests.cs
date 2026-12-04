using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · onde o vitral fica no tabuleiro e onde cada peça encaixa (HTML: C7, s, ox, oy e tx, ty), contra
    /// Tests/Golden/bench-pieces.json (Tools/extract/extract-bench-pieces.mjs).
    /// </summary>
    public sealed class TableBoardFitTests
    {
        private static JObject GoldenFile => Golden.File("bench-pieces");

        private static IEnumerable<string> Cases() =>
            ((JArray)GoldenFile["cases"]!).Select(c => (string)c["name"]!);

        private static JToken Case(string name) =>
            ((JArray)GoldenFile["cases"]!).First(c => (string)c["name"]! == name);

        [TestCaseSource(nameof(Cases))]
        public void For_GoldenWindow_CentersTheDrawingInTheBoard(string name)
        {
            var c = Case(name);
            var fit = TableBoardFit.For(HtmlWindows.Get((string)c["window"]!));
            Assert.AreEqual((double)c["board"]!["s"]!, fit.Scale, 1e-12, "s");
            Assert.AreEqual((double)c["board"]!["ox"]!, fit.Origin.x, 1e-9, "ox");
            Assert.AreEqual((double)c["board"]!["oy"]!, fit.Origin.y, 1e-9, "oy");
        }

        [TestCaseSource(nameof(Cases))]
        public void ToTable_PieceCenter_IsWhereThePieceFits(string name)
        {
            var c = Case(name);
            var glass = HtmlWindows.Get((string)c["window"]!);
            var cut = CutGenerator.Generate(glass, CutKind.Classic, (int)c["size"]!, HtmlFigures.Set);
            var fit = TableBoardFit.For(glass);
            var placed = ((JArray)c["placed"]!).Select(t => (int)t).ToList();
            var targets = (JArray)c["targets"]!;
            for (var i = 0; i < placed.Count; i++)
            {
                var t = fit.ToTable(cut.Pieces[placed[i]].Traits.Center);
                Assert.AreEqual((double)targets[i][0]!, t.x, 1e-9, $"peça {placed[i]} tx");
                Assert.AreEqual((double)targets[i][1]!, t.y, 1e-9, $"peça {placed[i]} ty");
            }
        }

        [Test]
        public void For_TallWindow_FillsTheHeightAndCentersTheWidth()
        {
            // 380 × 760: s = 1, o desenho ocupa 380 de largura no meio do tabuleiro de 800 a partir de y = 140 + 20.
            var glass = new StainedGlass("T", "retangulo", 380, 760,
                new[] { new double2(0, 0), new double2(380, 0), new double2(380, 760), new double2(0, 760) },
                new List<StainedGlassRegion>(), false, new List<PaintStroke>(), 4);
            var fit = TableBoardFit.For(glass);
            Assert.AreEqual(1, fit.Scale, 1e-12);
            Assert.AreEqual(new double2(560 + 210, 140 + 20), fit.Origin);
            Assert.AreEqual(new double2(770 + 190, 160 + 380), fit.ToTable(new double2(190, 380)));
        }
    }
}
