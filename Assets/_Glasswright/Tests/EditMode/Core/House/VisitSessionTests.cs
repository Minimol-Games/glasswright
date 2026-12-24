using System.Collections.Generic;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// C08 · a conversa da visita ao cliente: três falas, uma por clique, e a janela só libera depois da última; com
    /// "A casa faz" uma linha só. HTML: ln("visita") enter/GWsay/GWfim, VIS[eid].ante e NV.rep("vis").
    /// </summary>
    public sealed class VisitSessionTests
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
        public void Advance_ThreeLines_ThenTheWindowOpens()
        {
            var s = Accepted("E01");
            var v = new VisitSession(s, "E01");
            v.Start();
            Assert.AreEqual("cozinha", v.Room);
            Assert.IsFalse(v.Quick);
            Assert.AreEqual(0, v.Line);
            Assert.IsFalse(v.Finished, "a janela só libera depois da última fala (GWfim)");
            Assert.IsFalse(v.IsLastLine);
            v.Advance();
            v.Advance();
            Assert.AreEqual(2, v.Line);
            Assert.IsTrue(v.IsLastLine, "GWsay ultima");
            v.Advance();
            Assert.IsTrue(v.Finished);
            Assert.IsTrue(v.CanMeasure);
            v.Advance();
            Assert.AreEqual(2, v.Line, "depois da última nada avança");
        }

        [Test]
        public void Start_TheHouseTalks_OneSummaryLine()
        {
            var s = Accepted("E01");
            s.Options[CraftFlow.OptionId(CraftStage.Visit)] = "automatica";
            var v = new VisitSession(s, "E01");
            v.Start();
            Assert.IsTrue(v.Quick, "NV.auto(\"vis\")");
            Assert.AreEqual(VisitSession.ConversationLines - 1, v.Line, "a expressão é a da última fala");
            Assert.IsTrue(v.IsLastLine);
            Assert.IsFalse(v.Finished, "o resumo ainda pede um clique");
            v.Advance();
            Assert.IsTrue(v.Finished);
        }

        [Test]
        public void Start_CountsTheVisit_AndTheSecondCallsAdasNote()
        {
            var s = Accepted("E01");
            Assert.IsFalse(new VisitSession(s, "E01").Start(), "1ª visita");
            Assert.IsTrue(new VisitSession(s, "E01").Start(), "2ª visita: o bilhete da Ada (NV.rep)");
            Assert.AreEqual(2, s.StageRepeats[CraftStage.Visit.ToString()]);
        }

        [Test]
        public void Room_FollowsTheOrder()
        {
            var s = Accepted("E01");
            Assert.AreEqual("sala", new VisitSession(s, "E02").Room);
            Assert.AreEqual("capela", new VisitSession(s, "E05").Room);
        }
    }
}
