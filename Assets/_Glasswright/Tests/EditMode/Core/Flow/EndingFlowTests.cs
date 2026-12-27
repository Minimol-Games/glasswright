using Glasswright.Core.Flow;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>B18 · o fim da demo (HTML: NV.checkEnd, NV.cacoAntesDoFim).</summary>
    public sealed class EndingFlowTests
    {
        private static readonly HtmlContent C = HtmlContent.Instance;

        private static GameState AllLit()
        {
            var s = NewGameFactory.Create(C);
            foreach (var e in C.OrderSequence) s.Orders[e] = OrderStage.Delivered;
            s.MailDone = true;
            return s;
        }

        [Test]
        public void Next_WithEveryWindowLitAndTheMailRead_IsThePostcardThenTheFinale()
        {
            var s = AllLit();
            Assert.AreEqual(EndingStep.Postcard, EndingFlow.Next(s, C));
            EndingFlow.KeepPostcard(s);
            Assert.AreEqual(EndingStep.Finale, EndingFlow.Next(s, C));
            EndingFlow.Finish(s);
            Assert.AreEqual(EndingStep.None, EndingFlow.Next(s, C));
        }

        [Test]
        public void Next_WithAWindowMissing_IsNone()
        {
            var s = AllLit();
            s.Orders["E09"] = OrderStage.Built;
            Assert.AreEqual(EndingStep.None, EndingFlow.Next(s, C));
        }

        [Test]
        public void Next_WithMailToRead_IsNone()
        {
            var s = AllLit();
            s.MailDone = false;
            Assert.AreEqual(EndingStep.None, EndingFlow.Next(s, C));
        }
    }
}
