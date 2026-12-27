using Glasswright.Core.Flow;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Options
{
    /// <summary>H · correção de cor, brilho e movimento reduzido (HTML: GW102_CB, gw102_aplica e R.movReduzido).</summary>
    public sealed class ScreenCorrectionTests
    {
        private static readonly HtmlContent C = HtmlContent.Instance;

        private GameState _state;

        [SetUp]
        public void SetUp() => _state = NewGameFactory.Create(C);

        [Test]
        public void From_NewGame_ChangesNothing()
        {
            var c = ScreenCorrection.From(_state, C);
            Assert.AreEqual(ScreenCorrection.None, c);
            Assert.IsFalse(c.CorrectsColor);
        }

        // HTML: as linhas de feColorMatrix, sobre o vermelho puro e o verde puro.
        [TestCase("protan", 1, 0.4789, 0.5973, 0, 0.4769, -0.6887)]
        [TestCase("deutan", 1.4366, 0, -0.1842, -0.6314, 1, 0.1863)]
        [TestCase("tritan", 0.7412, 0.0751, 0, -0.4072, 0.5852, 0)]
        public void From_EachCorrection_UsesTheMatrixOfTheHtml(string kind, double rr, double rg, double rb, double gr, double gg, double gb)
        {
            _state.Options[OptionsCatalog.ColorCorrection] = kind;
            var c = ScreenCorrection.From(_state, C);
            Assert.IsTrue(c.CorrectsColor);
            Assert.AreEqual(new double3(rr, rg, rb), math.mul(c.Matrix, new double3(1, 0, 0)));
            Assert.AreEqual(new double3(gr, gg, gb), math.mul(c.Matrix, new double3(0, 1, 0)));
            Assert.AreEqual(1, math.cmin(math.mul(c.Matrix, new double3(1, 1, 1))), 2e-4, "o branco continua branco");
            Assert.AreEqual(1, math.cmax(math.mul(c.Matrix, new double3(1, 1, 1))), 2e-4);
        }

        [TestCase("80", 0.8)]
        [TestCase("100", 1)]
        [TestCase("120", 1.2)]
        [TestCase("nada", 1)]
        public void From_Brightness_IsThePercent(string value, double factor)
        {
            _state.Options[OptionsCatalog.Brightness] = value;
            var c = ScreenCorrection.From(_state, C);
            Assert.AreEqual(factor, c.Brightness, 1e-12);
            Assert.IsFalse(c.CorrectsColor);
        }

        [Test]
        public void IsMotionReduced_FollowsTheOption()
        {
            Assert.IsFalse(OptionsCatalog.IsMotionReduced(_state, C));
            _state.Options[OptionsCatalog.ReducedMotion] = "ligado";
            Assert.IsTrue(OptionsCatalog.IsMotionReduced(_state, C));
        }
    }
}
