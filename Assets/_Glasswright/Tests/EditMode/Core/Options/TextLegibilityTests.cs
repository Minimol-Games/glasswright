using Glasswright.Core.Flow;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Options
{
    /// <summary>H, A09 · letra de forma, espaço, fundo do texto e cursor (HTML: gw102_aplica e GW102.aplica).</summary>
    public sealed class TextLegibilityTests
    {
        private static readonly HtmlContent C = HtmlContent.Instance;

        private GameState _state;

        [SetUp]
        public void SetUp() => _state = NewGameFactory.Create(C);

        [Test]
        public void From_NewGame_ChangesNothing()
        {
            Assert.AreEqual(default(TextLegibility), TextLegibility.From(_state, C));
            Assert.AreEqual(CursorSize.Normal, TextLegibility.CursorOf(_state, C));
        }

        [TestCase(OptionsCatalog.PrintLettering, "ligada", true, false, false)]
        [TestCase(OptionsCatalog.TextSpacing, "amplo", false, true, false)]
        [TestCase(OptionsCatalog.TextBackground, "opaco", false, false, true)]
        public void From_EachOption_TurnsOnOnlyItsOwn(string id, string value, bool print, bool wide, bool solid)
        {
            _state.Options[id] = value;
            Assert.AreEqual(new TextLegibility(print, wide, solid), TextLegibility.From(_state, C));
        }

        [Test]
        public void From_HighContrast_IsItsOwnValue()
        {
            _state.Options[OptionsCatalog.HighContrast] = "ligado";
            var high = TextLegibility.From(_state, C);
            Assert.AreEqual(new TextLegibility(false, false, false, 100, true), high);
            Assert.AreNotEqual(default(TextLegibility), high);
            Assert.IsTrue(Glasswright.Core.Bench.Table.BenchTableOptions.From(_state, C).HighContrast);
        }

        [TestCase("100", 100)]
        [TestCase("125", 125)]
        [TestCase("200", 200)]
        public void From_TextSize_GivesThePercent(string value, int percent)
        {
            _state.Options[OptionsCatalog.TextSize] = value;
            Assert.AreEqual(new TextLegibility(false, false, false, percent), TextLegibility.From(_state, C));
            Assert.AreEqual(percent, TextLegibility.From(_state, C).TextPercent);
        }

        [TestCase(100, 100)]
        [TestCase(150, 137.5)]
        [TestCase(200, 175)]
        public void PaperPercentOf_GrowsThreeQuarters(int text, double paper) =>
            Assert.AreEqual(paper, TextLegibility.PaperPercentOf(text), 1e-9);

        [TestCase("normal", CursorSize.Normal)]
        [TestCase("grande", CursorSize.Large)]
        [TestCase("enorme", CursorSize.Huge)]
        public void CursorOf_EachValue_GivesTheSize(string value, CursorSize size)
        {
            _state.Options[OptionsCatalog.Cursor] = value;
            Assert.AreEqual(size, TextLegibility.CursorOf(_state, C));
        }
    }
}
