using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>
    /// A12 · auto-reparo anti-soft-lock. HTML: NV.arruma (L17023) com o embrulho da galeria (L24003). Cada incoerência tem o
    /// seu conserto; se ainda não houver saída, o Sr. Hale deixa o vidro fiado ou chega a próxima carta.
    /// </summary>
    public sealed class RepairFlowTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState Game()
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            return s;
        }

        [Test]
        public void OrphanLetter_GoesBackToTheMail()
        {
            var s = Game();
            s.Orders["E01"] = OrderStage.Letter;

            RepairFlow.Repair(s, C);

            Assert.IsTrue(s.Mail.Any(m => m.Kind == MailKind.Order && m.OrderId == "E01"));
            Assert.IsFalse(s.MailDone);
        }

        [Test]
        public void GuardedButAccepted_LeavesTheBoard()
        {
            var s = Game();
            s.Orders["E01"] = OrderStage.Accepted;
            s.CurrentOrder = "E01";
            s.Accepted = true;
            s.Glass.Guarded.Add("E01");

            RepairFlow.Repair(s, C);

            CollectionAssert.DoesNotContain(s.Glass.Guarded, "E01");
        }

        [Test]
        public void StaleMail_IsRemoved()
        {
            var s = Game();
            s.Orders["E01"] = OrderStage.Accepted;
            s.CurrentOrder = "E01";
            s.Accepted = true;
            s.Mail.Add(MailItem.Order("E01"));

            RepairFlow.Repair(s, C);

            Assert.IsFalse(s.Mail.Any(m => m.Kind == MailKind.Order && m.OrderId == "E01"));
        }

        [Test]
        public void AcceptedOrphan_WithoutCurrent_BecomesTheCurrentOrder()
        {
            var s = Game();
            s.Orders["E01"] = OrderStage.Accepted;

            RepairFlow.Repair(s, C);

            Assert.AreEqual("E01", s.CurrentOrder);
            Assert.AreEqual(OrderStage.Accepted, s.Orders["E01"]);
        }

        [Test]
        public void AcceptedOrphan_WithAnotherCurrent_GoesBackToTheMail()
        {
            var s = Game();
            s.Orders["E01"] = OrderStage.Accepted;
            s.Orders["E02"] = OrderStage.Accepted;
            s.CurrentOrder = "E02";
            s.Accepted = true;

            RepairFlow.Repair(s, C);

            Assert.AreEqual(OrderStage.Letter, s.Orders["E01"]);
            Assert.IsTrue(s.Mail.Any(m => m.Kind == MailKind.Order && m.OrderId == "E01"));
        }

        [Test]
        public void CurrentDelivered_TurnsTheDay()
        {
            var s = Game();
            s.Orders["E01"] = OrderStage.Delivered;
            s.CurrentOrder = "E01";

            RepairFlow.Repair(s, C);

            Assert.IsNull(s.CurrentOrder);
            Assert.AreEqual(2, s.Day);
        }

        [Test]
        public void CurrentWithoutStage_BecomesAccepted()
        {
            var s = Game();
            s.Orders["E01"] = OrderStage.Letter;
            s.CurrentOrder = "E01";
            s.Mail.Add(MailItem.Order("E01"));

            RepairFlow.Repair(s, C);

            Assert.AreEqual(OrderStage.Accepted, s.Orders["E01"]);
        }

        [Test]
        public void AcceptedWithoutCurrent_ClearsTheFlag()
        {
            var s = Game();
            s.Accepted = true;
            RepairFlow.Repair(s, C);
            Assert.IsFalse(s.Accepted);
        }

        [Test]
        public void GalleryUnlockLate_UnlocksTheFolder()
        {
            var s = Game();
            s.Beat = 3;
            RepairFlow.Repair(s, C);
            Assert.IsTrue(s.GalleryUnlocked);
        }

        [Test]
        public void BoardOnBusyTable_ReturnsTheDesignToTheFolder()
        {
            var s = Game();
            s.Orders["E01"] = OrderStage.Accepted;
            s.CurrentOrder = "E01";
            s.Accepted = true;
            s.Panels = PanelsLocation.Table;
            s.ActiveBoard = new GalleryBoard { StainedGlass = "V02", Cut = "classico", Size = 108, Scale = "real", Stage = BoardStage.Card };

            RepairFlow.Repair(s, C);

            Assert.IsNull(s.ActiveBoard);
        }

        [Test]
        public void NoExit_GuardedLetterWithoutGlass_MrHaleLeavesTheGlassOnCredit()
        {
            // HTML: arruma — "Deixei no seu pátio o vidro que faltava. Fica fiado."
            var s = Game();
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            s.Orders["E03"] = OrderStage.Letter;
            s.Glass.Guarded.Add("E03");

            var result = RepairFlow.Repair(s, C);

            Assert.IsTrue(result.GlassOnCredit);
            Assert.IsTrue(GlassFlow.HasGlassFor(s, C, "E03"));
            Assert.AreEqual(0, s.Coins);
        }

        [Test]
        public void NoExit_AllDelivered_ReachesTheEnd()
        {
            // HTML: arruma — sem saída, sem encomenda e sem correio, tudo entregue: NV.checkEnd (as seis janelas acesas)
            var s = Game();
            foreach (var e in C.OrderSequence) s.Orders[e] = OrderStage.Delivered;
            s.Beat = 9;
            s.AdaPostcardSent = true;
            s.GalleryUnlocked = true;

            var result = RepairFlow.Repair(s, C);

            Assert.IsTrue(result.ReachedEnd);
            Assert.IsTrue(s.MailDone);
        }

        [Test]
        public void HealthyState_ReportsNothingToRepair()
        {
            var s = NewGameFactory.Create(C);
            var result = RepairFlow.Repair(s, C);
            Assert.AreEqual(0, result.Repaired.Count);
            Assert.IsFalse(result.GlassOnCredit);
        }
    }
}
