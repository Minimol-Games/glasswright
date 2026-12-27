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
