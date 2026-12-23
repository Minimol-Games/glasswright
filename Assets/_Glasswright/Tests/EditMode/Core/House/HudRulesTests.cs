using Glasswright.Core.House;
using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>E10 · o HUD cedo (HTML: v6 A-11, body.gwHudCedo).</summary>
    public sealed class HudRulesTests
    {
        [Test]
        public void Early_UntilTheFirstOrderIsAccepted()
        {
            var s = new GameState();
            Assert.IsTrue(HudRules.Early(s), "jogo novo");
            s.Orders["E01"] = OrderStage.Letter;
            Assert.IsTrue(HudRules.Early(s), "a carta ainda não foi aceita");
            s.Orders["E01"] = OrderStage.Accepted;
            Assert.IsFalse(HudRules.Early(s));
            Assert.IsFalse(HudRules.Early(new GameState { Accepted = true }));
        }
    }
}
