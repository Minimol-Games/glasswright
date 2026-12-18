using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>H · os símbolos de cor sobre as peças (HTML: _desenharPeca com r.simbolos).</summary>
    public sealed class ColorSymbolsTests
    {
        [TestCase(ColorFamily.Reds, ColorSymbol.Circle)]
        [TestCase(ColorFamily.Yellows, ColorSymbol.Triangle)]
        [TestCase(ColorFamily.Greens, ColorSymbol.Square)]
        [TestCase(ColorFamily.Blues, ColorSymbol.Diamond)]
        [TestCase(ColorFamily.Purples, ColorSymbol.Star)]
        [TestCase(ColorFamily.Neutrals, ColorSymbol.Cross)]
        public void For_Family_IsTheHtmlGlyph(ColorFamily family, ColorSymbol symbol) =>
            Assert.AreEqual(symbol, ColorSymbols.For(family));

        [Test]
        public void Anchor_Held_RisesWithThePieceAndSixMore()
        {
            var at = new double2(100, 200);
            Assert.AreEqual(at, ColorSymbols.Anchor(at, false, new double2(5, 5), 1));
            Assert.AreEqual(new double2(103, 200 - 6 * .5 - 6), ColorSymbols.Anchor(at, true, new double2(3, 0), .5));
        }

        [Test]
        public void Shows_OnlyLooseGlassWithAFamily()
        {
            var glass = HtmlWindows.Get("V07");
            var t = new BenchTable(glass, CutGenerator.Generate(glass, CutKind.Classic, 48),
                new TableSetup { Seed = 11, Rotation = false, Flips = false });
            var loose = t.Pieces.First(p => !p.Placed && p.Shape.Family.HasValue);
            Assert.IsTrue(ColorSymbols.Shows(loose));
            var placed = t.Pieces.First(t.CanPlace);
            t.PlaceDirect(placed);
            Assert.IsFalse(ColorSymbols.Shows(placed), "HTML: !o.enc");
        }
    }
}
