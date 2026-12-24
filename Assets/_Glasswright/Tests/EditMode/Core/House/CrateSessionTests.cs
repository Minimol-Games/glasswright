using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// C15 · a expedição: a casa embala tudo de uma vez (v10 C2: o caixote é sempre da casa), o caixote vai para a
    /// carroça e, na encomenda por carta, o Sr. Tobin o leva e a encomenda é entregue. HTML: ln("expedicao") com
    /// "Embalar tudo de uma vez", "Carregar na carroça"/"Despachar com o Sr. Tobin", NV.tobinLine e NV.depart.
    /// </summary>
    public sealed class CrateSessionTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState InTheYard(string orderId)
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            OrderFlow.Arrive(s, C, orderId);
            MailFlow.ReadNext(s, C);
            ProductionFlow.Measure(s);
            ProductionFlow.CompleteOnBench(s);
            ProductionFlow.CarryToYard(s);
            return s;
        }

        [Test]
        public void New_WithThePanelsInTheYard_IsPacking()
        {
            var crate = new CrateSession(InTheYard("E01"), C);
            Assert.AreEqual(CrateStep.Packing, crate.Step);
        }

        [Test]
        public void PackAll_PutsThePanelsInTheCrate_AndCountsTheStage()
        {
            var s = InTheYard("E01");
            var crate = new CrateSession(s, C);
            Assert.IsTrue(crate.PackAll());
            Assert.AreEqual(CrateStep.Packed, crate.Step);
            Assert.AreEqual(PanelsLocation.Crate, s.Panels, "HTML: de.panels = \"caixote\"");
            Assert.AreEqual(1, s.StageRepeats[nameof(CraftStage.Crate)], "HTML: NV.rep(\"cx\")");
            Assert.IsFalse(crate.PackAll(), "uma vez só");
        }

        [Test]
        public void Load_PutsTheCrateOnTheCart()
        {
            var s = InTheYard("E01");
            var crate = new CrateSession(s, C);
            Assert.IsFalse(crate.Load(), "antes de embalar");
            crate.PackAll();
            Assert.IsTrue(crate.Load());
            Assert.AreEqual(CrateStep.Loaded, crate.Step);
            Assert.AreEqual(PanelsLocation.Cart, s.Panels, "HTML: de.panels = \"carroca\"");
            Assert.IsTrue(s.Shipped);
        }

        [Test]
        public void Dispatch_LetterOrder_IsDelivered()
        {
            var s = InTheYard("E03");
            var crate = new CrateSession(s, C);
            Assert.IsTrue(crate.IsLetter);
            crate.PackAll();
            Assert.IsNull(crate.Dispatch(), "só com o caixote na carroça");
            crate.Load();
            var pending = s.Pending.Count;
            Assert.IsNotNull(crate.Dispatch(), "HTML: NV.depart → NV.deliver(eid)");
            Assert.AreEqual(CrateStep.Dispatched, crate.Step);
            Assert.AreEqual(OrderStage.Delivered, s.Orders["E03"]);
            Assert.AreEqual(pending + 1, s.Pending.Count);
            Assert.IsNull(crate.Dispatch(), "uma vez só");
        }

        [Test]
        public void Dispatch_CityOrder_WaitsForTheInstallation()
        {
            var s = InTheYard("E01");
            var crate = new CrateSession(s, C);
            Assert.IsFalse(crate.IsLetter);
            crate.PackAll();
            crate.Load();
            Assert.IsNull(crate.Dispatch(), "a encomenda presencial segue pelo mapa até a instalação");
            Assert.AreEqual(CrateStep.Loaded, crate.Step);
        }

        [Test]
        public void New_ResumesFromWhereThePanelsAre()
        {
            var s = InTheYard("E01");
            ProductionFlow.Pack(s);
            Assert.AreEqual(CrateStep.Packed, new CrateSession(s, C).Step);
            ProductionFlow.LoadCart(s);
            Assert.AreEqual(CrateStep.Loaded, new CrateSession(s, C).Step);
        }

        [TestCase(1, 0)]
        [TestCase(6, 5)]
        [TestCase(7, 0)]
        [TestCase(10, 3)]
        public void TobinRemark_TurnsWithTheDay(int day, int index)
        {
            // HTML: NV.FALAS.cam[(NV.dia() - 1) % NV.FALAS.cam.length], com 6 falas.
            Assert.AreEqual(index, CrateSession.TobinRemark(day, 6));
        }
    }
}
