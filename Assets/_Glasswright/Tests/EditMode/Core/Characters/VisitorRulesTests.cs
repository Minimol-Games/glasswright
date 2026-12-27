using Glasswright.Core.Characters;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Characters
{
    /// <summary>F02, C18 · o Sr. Tobin no pátio e quem bate à porta (HTML: GWFIG.tobinPresente, NV.vidTobin, GWbatida).</summary>
    public sealed class VisitorRulesTests
    {
        private static GameState WithGlass(bool ordered = false)
        {
            var s = new GameState { Glass = new GlassState() };
            if (ordered) s.Glass.Ordered = new GlassAmounts().Set("az", 0.4);
            return s;
        }

        [TestCase(PanelsLocation.None, false)]
        [TestCase(PanelsLocation.Table, false)]
        [TestCase(PanelsLocation.Yard, true)]
        [TestCase(PanelsLocation.Crate, true)]
        [TestCase(PanelsLocation.Cart, true)]
        [TestCase(PanelsLocation.Installed, false)]
        public void TobinInTheYard_FollowsThePanels(PanelsLocation panels, bool there) =>
            Assert.AreEqual(there, VisitorRules.TobinInTheYard(new GameState { Panels = panels }));

        [Test]
        public void TobinInTheYard_WithGlassOnTheCart_UntilItIsUnloaded()
        {
            var s = WithGlass(ordered: true);
            Assert.IsFalse(VisitorRules.TobinInTheYard(s), "o vidro pago só chega amanhã");
            GlassFlow.ArriveOrdered(s);
            Assert.IsTrue(VisitorRules.TobinInTheYard(s));
            GlassFlow.Unload(s);
            Assert.IsFalse(VisitorRules.TobinInTheYard(s));
        }

        [Test]
        public void AnswerTheDoor_GlassArrived_IsTobin_BeforeThePostman_AndOnlyOnce()
        {
            var s = WithGlass(ordered: true);
            s.Mail.Add(MailItem.LetterFrom("hale"));
            GlassFlow.ArriveOrdered(s);
            Assert.AreEqual(CharacterId.Tobin, VisitorRules.AnswerTheDoor(s));
            Assert.AreEqual(1, s.Glass.TobinVisits);
            Assert.AreEqual(CharacterId.Pell, VisitorRules.AnswerTheDoor(s), "o vidro já foi anunciado");
        }

        [Test]
        public void AnswerTheDoor_GlassAlreadyUnloaded_IsNotAnnounced()
        {
            var s = WithGlass(ordered: true);
            GlassFlow.ArriveOrdered(s);
            GlassFlow.Unload(s);
            Assert.IsNull(VisitorRules.AnswerTheDoor(s));
            Assert.AreEqual(0, s.Glass.TobinVisits);
        }

        [Test]
        public void AnswerTheDoor_Mail_IsThePostman_OncePerDay()
        {
            var s = new GameState { Day = 2 };
            Assert.IsNull(VisitorRules.AnswerTheDoor(s), "sem carta ninguém bate");
            s.Mail.Add(MailItem.LetterFrom("hale"));
            Assert.AreEqual(CharacterId.Pell, VisitorRules.AnswerTheDoor(s));
            Assert.IsNull(VisitorRules.AnswerTheDoor(s), "HTML: de.gwBatidaDia === NV.dia()");
            s.Day = 3;
            Assert.AreEqual(CharacterId.Pell, VisitorRules.AnswerTheDoor(s));
        }

        [Test]
        public void AnswerTheDoor_MailAlreadyRead_IsNobody()
        {
            var s = new GameState { Day = 2, MailDone = true };
            s.Mail.Add(MailItem.LetterFrom("hale"));
            Assert.IsNull(VisitorRules.AnswerTheDoor(s));
        }

        // HTML: à porta nt = 1, 2, 3 → chega2, chega3, chega1; na charrete ((nt || 1) + 2) % 3 + 1.
        [TestCase(0, 0, 0)]
        [TestCase(1, 1, 0)]
        [TestCase(2, 2, 1)]
        [TestCase(3, 0, 2)]
        public void TobinLines_TakeTurns(int visits, int door, int cart)
        {
            var s = WithGlass();
            s.Glass.TobinVisits = visits;
            Assert.AreEqual(door, VisitorRules.TobinLineAtTheDoor(s));
            Assert.AreEqual(cart, VisitorRules.TobinLineAtTheCart(s));
        }
    }
}
