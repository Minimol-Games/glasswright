using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// C10 · a instalação: painéis de baixo para cima, massa, pano e entrega. HTML: ln("instal"), n.GWmFim, n.GWpanoCai
    /// e n.GWrevFim.
    /// </summary>
    public sealed class InstallSessionTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState AtTheClient(string orderId)
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            OrderFlow.Arrive(s, C, orderId);
            MailFlow.ReadNext(s, C);
            ProductionFlow.Measure(s);
            ProductionFlow.CompleteOnBench(s);
            ProductionFlow.CarryToYard(s);
            ProductionFlow.Pack(s);
            ProductionFlow.LoadCart(s);
            return s;
        }

        private static InstallSession AtThePutty(GameState s)
        {
            var session = new InstallSession(s, C, "E01");
            while (session.Step == InstallStep.Panels) session.PlacePanel();
            return session;
        }

        [TestCase("E01")]
        [TestCase("E02")]
        [TestCase("E05")]
        public void PlacePanel_AllOfThem_OpensThePutty(string orderId)
        {
            var session = new InstallSession(AtTheClient(orderId), C, orderId);
            Assert.That(session.PanelCount, Is.InRange(1, 3));
            for (var i = 0; i < session.PanelCount; i++)
            {
                Assert.AreEqual(InstallStep.Panels, session.Step);
                Assert.IsTrue(session.PlacePanel());
                Assert.AreEqual(i + 1, session.PanelsPlaced);
            }
            Assert.AreEqual(InstallStep.Putty, session.Step);
            Assert.IsFalse(session.PlacePanel(), "não há mais painel");
        }

        [Test]
        public void FinishPutty_ByKey_IsASinglePass()
        {
            var session = AtThePutty(AtTheClient("E01"));
            for (var i = 0; i < 4; i++)
            {
                Assert.IsFalse(session.PuttyIsEnough);
                session.Knife.Hold(1);
                session.Knife.ReleaseHold();
            }
            Assert.IsTrue(session.PuttyIsEnough);
            Assert.AreEqual(PuttyGrade.SinglePass, session.FinishPutty());
            Assert.AreEqual(InstallStep.Cloth, session.Step);
            Assert.IsNull(session.FinishPutty(), "uma vez só");
        }

        [Test]
        public void PuttyByTheHouse_OnlyWithTheCraftOption_SealsTheWholeFrame()
        {
            var s = AtTheClient("E01");
            var session = AtThePutty(s);
            Assert.IsFalse(session.PuttyByTheHouse(), "à mão, a casa não passa a massa");
            s.Options[CraftFlow.OptionId(CraftStage.Putty)] = "automatica";
            Assert.IsTrue(session.PuttyByTheHouse());
            Assert.IsTrue(session.PuttyIsEnough);
            Assert.AreEqual(PuttyGrade.SinglePass, session.FinishPutty(), "HTML: qual = 1 e M.lift = 0");
        }

        [TestCase(1.0, 2, PuttyGrade.SinglePass)]
        [TestCase(1.0, 3, PuttyGrade.WellSealed)]
        [TestCase(0.8, 0, PuttyGrade.WellSealed)]
        [TestCase(0.52, 0, PuttyGrade.Sealed)]
        public void FinishPutty_GradesByQualityAndLifts(double amount, int lifts, PuttyGrade grade)
        {
            var session = AtThePutty(AtTheClient("E01"));
            for (var i = 0; i < lifts; i++)
            {
                session.Knife.Follow(0, 0, 400, 1 / 60.0);
                session.Knife.Release();
            }
            session.Bead.Deposit(0, 1, amount, 0.3);
            Assert.IsTrue(session.PuttyIsEnough);
            Assert.AreEqual(grade, session.FinishPutty());
            Assert.AreEqual(1, session.Bead.Quality, 1e-9, "a massa assenta e fecha as falhas");
        }

        [Test]
        public void FinishAll_OnlyWhenTheHouseInstalls_OrCozySkips()
        {
            var s = AtTheClient("E01");
            s.PlayStyle = PlayStyle.Workshop;
            var session = new InstallSession(s, C, "E01");
            Assert.IsFalse(session.FinishAll());

            s.Options[CraftFlow.OptionId(CraftStage.Install)] = "automatica";
            Assert.IsTrue(session.HouseInstalls);
            Assert.IsTrue(session.FinishAll());
            Assert.AreEqual(InstallStep.Cloth, session.Step);
            Assert.AreEqual(session.PanelCount, session.PanelsPlaced);

            s.Options.Remove(CraftFlow.OptionId(CraftStage.Install));
            s.PlayStyle = PlayStyle.Cozy;
            session = AtThePutty(s);
            Assert.IsTrue(session.CanSkip, "HTML: GWinstalPular vale até a massa");
            Assert.IsTrue(session.FinishAll());
            Assert.IsFalse(session.CanSkip);
        }

        [Test]
        public void Reveal_DeliversTheOrder_Once()
        {
            var s = AtTheClient("E01");
            var session = AtThePutty(s);
            Assert.IsFalse(session.Reveal(), "falta a massa");
            Assert.AreEqual(OrderStage.Built, s.Orders["E01"]);
            session.Bead.Fill(1);
            session.FinishPutty();

            Assert.IsTrue(session.Reveal());
            Assert.AreEqual(InstallStep.Revealed, session.Step);
            Assert.AreEqual(OrderStage.Delivered, s.Orders["E01"]);
            Assert.IsTrue(s.Installed);
            Assert.AreEqual(PanelsLocation.Installed, s.Panels);
            Assert.AreEqual(1, s.StageRepeats[nameof(CraftStage.Install)], "HTML: NV.rep(\"inst\")");
            Assert.AreEqual(1, s.Pending.Count);
            Assert.AreEqual(s.Pending[0].Total, session.Payment.Value.Total);
            Assert.AreEqual(s.PendingTitleOrder == "E01", session.Promoted);

            Assert.IsFalse(session.Reveal(), "entrega uma vez só");
            Assert.AreEqual(1, s.Pending.Count);
            session.CloseCard();
            Assert.AreEqual(InstallStep.Done, session.Step);
        }

        [Test]
        public void Memory_StartsDone_AndChangesNothing()
        {
            var s = AtTheClient("E01");
            var session = new InstallSession(s, C, "E01", memory: true);
            Assert.AreEqual(InstallStep.Done, session.Step);
            Assert.AreEqual(session.PanelCount, session.PanelsPlaced);
            Assert.AreEqual(1, session.Bead.Quality, 1e-9);
            Assert.IsFalse(session.CanSkip);
            Assert.IsFalse(session.PlacePanel());
            Assert.IsFalse(session.Reveal());
            Assert.AreEqual(0, s.Pending.Count);
            Assert.IsFalse(s.Installed);
        }
    }
}
