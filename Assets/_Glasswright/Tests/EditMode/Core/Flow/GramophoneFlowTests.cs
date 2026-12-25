using Glasswright.Core.Flow;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>C17 · HTML: ln("vitrola"), NV.discSync, NV.playDisc e NV.discoAbrir.</summary>
    public sealed class GramophoneFlowTests
    {
        private static GameState Game() => NewGameFactory.Create(HtmlContent.Instance);

        [Test]
        public void NewGame_PlaysTheHouseRecord()
        {
            var s = Game();
            Assert.AreEqual("oficina", s.RecordOnPlatter);
            Assert.IsTrue(s.RecordPlaying);
        }

        [Test]
        public void Choose_OwnedRecord_PlaysIt()
        {
            var s = Game();
            s.OwnedRecords.Add("sala");
            Assert.IsTrue(GramophoneFlow.Choose(s, "sala"));
            Assert.AreEqual("sala", s.RecordOnPlatter);
            Assert.IsTrue(s.RecordPlaying);
        }

        [TestCase("oficina", TestName = "Choose_TheOneOnThePlatter_IsRefused")]
        [TestCase("padaria", TestName = "Choose_NotOwned_IsRefused")]
        public void Choose_Refused(string id)
        {
            var s = Game();
            Assert.IsFalse(GramophoneFlow.Choose(s, id));
            Assert.AreEqual("oficina", s.RecordOnPlatter);
        }

        [Test]
        public void Choose_WithTheNeedleUp_IsRefused()
        {
            // HTML: on: n.step === 0 || n.step === 3
            var s = Game();
            s.OwnedRecords.Add("sala");
            GramophoneFlow.LiftNeedle(s);
            Assert.IsFalse(GramophoneFlow.Choose(s, "sala"));
        }

        [Test]
        public void Needle_LiftsAndLowersOnTheSameRecord()
        {
            var s = Game();
            Assert.IsFalse(GramophoneFlow.LowerNeedle(s));
            Assert.IsTrue(GramophoneFlow.LiftNeedle(s));
            Assert.IsFalse(s.RecordPlaying);
            Assert.IsFalse(GramophoneFlow.LiftNeedle(s));
            Assert.IsTrue(GramophoneFlow.LowerNeedle(s));
            Assert.IsTrue(s.RecordPlaying);
            Assert.AreEqual("oficina", s.RecordOnPlatter);
        }

        [Test]
        public void OpenPackage_PlaysTheFirstNewRecord()
        {
            var s = Game();
            GramophoneFlow.LiftNeedle(s);
            RecordsFlow.Open(s, new[] { "biblioteca", "sala" });
            Assert.AreEqual("biblioteca", s.RecordOnPlatter);
            Assert.IsTrue(s.RecordPlaying);
        }
    }
}
