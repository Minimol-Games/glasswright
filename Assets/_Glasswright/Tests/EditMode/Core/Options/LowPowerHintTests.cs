using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Options
{
    /// <summary>H · quando o jogo sugere o baixo consumo (HTML: _e).</summary>
    public sealed class LowPowerHintTests
    {
        private static readonly IGameContent C = HtmlContent.Instance;
        private GameState _state;
        private LowPowerHint _hint;

        [SetUp]
        public void SetUp()
        {
            _state = NewGameFactory.Create(C);
            _hint = new LowPowerHint();
        }

        // Anda até o aviso ou até os segundos acabarem; devolve quanto andou, ou -1 sem aviso.
        private double Run(double fps, double seconds)
        {
            var t = 0.0;
            while (t < seconds)
            {
                t += 1 / fps;
                if (_hint.Advance(_state, C, 1 / fps)) return t;
            }
            return -1;
        }

        [Test]
        public void Advance_SlowFromTheStart_SuggestsAfterEighteenSeconds_Once()
        {
            Assert.AreEqual(18, Run(20, 60), .15, "8 s ignorados e 10 s lentos");
            Assert.IsTrue(_state.LowPowerSuggested);
            Assert.AreEqual(-1, Run(20, 60), "uma vez por jogo");
            _hint = new LowPowerHint();
            Assert.AreEqual(-1, Run(20, 60), "também depois de recarregar");
        }

        [Test]
        public void Advance_AtFortyOrMore_NeverSuggests()
        {
            Assert.AreEqual(-1, Run(41, 120));
            Assert.IsFalse(_state.LowPowerSuggested);
        }

        [Test]
        public void Advance_FastTime_DiscountsDouble()
        {
            Run(60, 8);
            Assert.AreEqual(-1, Run(20, 8));
            Run(60, 5); // desconta tudo
            Assert.AreEqual(-1, Run(20, 9));
            Assert.Greater(Run(20, 3), 0);
        }

        [Test]
        public void Advance_LowPowerOn_NeverSuggests()
        {
            _state.Options[OptionsCatalog.LowPower] = "ligado";
            Assert.AreEqual(-1, Run(20, 60));
            Assert.IsFalse(_state.LowPowerSuggested);
        }
    }
}
