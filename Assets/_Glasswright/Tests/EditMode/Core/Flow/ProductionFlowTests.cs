using Glasswright.Core.Flow;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>
    /// B03/C09–C15 · as etapas da encomenda em produção: medir, montar na bancada, levar ao pátio, embalar e carregar,
    /// instalar. HTML: medição (app.js L8533), GW.closeBench (L2225), mesa (L11622), caixote (L12732, L13152), instalação
    /// (L9103) e os lençóis (NV.pullSheet / clearSheet).
    /// </summary>
    public sealed class ProductionFlowTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState Accepted(string orderId)
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            OrderFlow.Arrive(s, C, orderId);
            MailFlow.ReadNext(s, C);
            return s;
        }

        [Test]
        public void Measure_MarksTheWindowMeasured()
        {
            var s = Accepted("E01");
            s.Day = 1;
            Assert.IsTrue(ProductionFlow.Measure(s));
            Assert.IsTrue(s.Measured);
            Assert.AreEqual(OrderStage.Measured, s.Orders["E01"]);
            Assert.AreEqual(1, s.MeasuredDay);
        }

        [Test]
        public void CompleteOnBench_LeavesPanelsOnTheTable()
        {
            var s = Accepted("E01");
            ProductionFlow.Measure(s);
            Assert.IsTrue(ProductionFlow.CompleteOnBench(s));
            Assert.IsTrue(s.Built);
            Assert.AreEqual(PanelsLocation.Table, s.Panels);
            Assert.AreEqual(OrderStage.Built, s.Orders["E01"]);
            Assert.AreEqual(1, s.ToolLevel);
        }

        [Test]
        public void CarryCrateAndLoad_MovePanelsToTheCart()
        {
            var s = Accepted("E01");
            ProductionFlow.Measure(s);
            ProductionFlow.CompleteOnBench(s);

            Assert.IsTrue(ProductionFlow.CarryToYard(s));
            Assert.AreEqual(PanelsLocation.Yard, s.Panels);
            Assert.IsTrue(s.Lit);

            Assert.IsTrue(ProductionFlow.Pack(s));
            Assert.AreEqual(PanelsLocation.Crate, s.Panels);

            Assert.IsTrue(ProductionFlow.LoadCart(s));
            Assert.AreEqual(PanelsLocation.Cart, s.Panels);
            Assert.IsTrue(s.Shipped);
        }

        [Test]
        public void Install_CityOrder_PanelsGoIntoTheWindow()
        {
            var s = Accepted("E01");
            ProductionFlow.Measure(s);
            ProductionFlow.CompleteOnBench(s);
            ProductionFlow.CarryToYard(s);
            ProductionFlow.Pack(s);
            ProductionFlow.LoadCart(s);

            Assert.IsTrue(ProductionFlow.Install(s, C));
            Assert.IsTrue(s.Installed);
            Assert.AreEqual(PanelsLocation.Installed, s.Panels);
        }

        [Test]
        public void Install_LetterOrder_IsNotPossible()
        {
            var s = Accepted("E03");
            ProductionFlow.CompleteOnBench(s);
            ProductionFlow.CarryToYard(s);
            ProductionFlow.Pack(s);
            ProductionFlow.LoadCart(s);
            Assert.IsFalse(ProductionFlow.Install(s, C));
        }

        [Test]
        public void Steps_OutOfOrder_AreRefused()
        {
            var s = Accepted("E01");
            Assert.IsFalse(ProductionFlow.CarryToYard(s), "sem painéis na mesa");
            Assert.IsFalse(ProductionFlow.LoadCart(s), "sem caixote");
        }

        [Test]
        public void PullSheet_Uncovers()
        {
            var s = NewGameFactory.Create(C);
            ProductionFlow.PullSheet(s, "mesa");
            Assert.AreEqual(0, s.Sheets["mesa"]);
        }
    }
}
