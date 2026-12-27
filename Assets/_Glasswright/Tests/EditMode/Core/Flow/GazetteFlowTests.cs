using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>E13, B14 · a Gazeta do título novo (HTML: NV.tituloMomento, GW94.gzDados, GW94.gazeta).</summary>
    public sealed class GazetteFlowTests
    {
        private static readonly HtmlContent C = HtmlContent.Instance;

        private static GameState Promoted(int title, string order)
        {
            var s = NewGameFactory.Create(C);
            s.Prestige = C.TitleThresholds[title];
            s.PendingTitleIndex = title;
            s.PendingTitleOrder = order;
            if (order != null) s.Orders[order] = OrderStage.Delivered;
            return s;
        }

        [Test]
        public void Pending_WithoutANewTitle_IsNull() => Assert.IsNull(GazetteFlow.Pending(NewGameFactory.Create(C), C));

        [Test]
        public void Pending_TellsTheTitleAndTheOrder()
        {
            var issue = GazetteFlow.Pending(Promoted(1, "E02"), C);
            Assert.AreEqual(1, issue.Value.TitleIndex);
            Assert.AreEqual("E02", issue.Value.OrderId);
        }

        [Test]
        public void Pending_WithoutTheOrder_UsesTheLastDelivered()
        {
            var s = Promoted(2, null);
            s.Orders["E01"] = s.Orders["E02"] = OrderStage.Delivered;
            Assert.AreEqual("E02", GazetteFlow.Pending(s, C).Value.OrderId);
        }

        [Test]
        public void Pending_InRelax_IsForgotten()
        {
            var s = Promoted(1, "E02");
            s.GlassMode = GlassMode.Relax;
            Assert.IsNull(GazetteFlow.Pending(s, C));
            Assert.IsNull(s.PendingTitleIndex);
        }

        [Test]
        public void Keep_PutsOneCuttingPerTitleInTheNotebook()
        {
            var s = Promoted(1, "E02");
            s.Day = 5;
            GazetteFlow.Keep(s, GazetteFlow.Pending(s, C).Value);
            Assert.IsNull(GazetteFlow.Pending(s, C));
            Assert.IsNull(s.PendingTitleOrder);
            GazetteFlow.Keep(s, new GazetteIssue(1, "E03"));
            var cutting = s.GazetteCuttings.Single();
            Assert.AreEqual("E03", cutting.OrderId);
            Assert.AreEqual(5, cutting.Day);
        }
    }
}
