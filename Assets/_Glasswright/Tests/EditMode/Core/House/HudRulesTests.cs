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

        [Test]
        public void Nail_ShowsTheFirstThreeThingsOnTheWay()
        {
            var s = new GameState();
            Assert.IsEmpty(HudRules.Nail(s), "nada pago: sem prego");
            s.Pending.Add(new PendingPayment { OrderId = "E01" });
            var tags = HudRules.Nail(s);
            Assert.AreEqual(1, tags.Count);
            Assert.AreEqual(ArrivingKind.Payment, tags[0].Kind);

            s.PackagesMailed.Add("lupa");
            s.Package.Add("pano");
            s.OrderedRecords.Add(new RecordOrder { RecordId = "d1", ArrivalDay = 4 });
            tags = HudRules.Nail(s);
            Assert.AreEqual(HudRules.NailTags, tags.Count, "o vale fica de fora: no máximo três linhas");
            Assert.AreEqual(ArrivingKind.Package, tags[0].Kind);
            Assert.IsTrue(tags[0].Arrived, "o que chegou vem antes");
            Assert.AreEqual(ArrivingKind.Record, tags[2].Kind);
            Assert.AreEqual(4, tags[2].Day);
        }
    }
}
