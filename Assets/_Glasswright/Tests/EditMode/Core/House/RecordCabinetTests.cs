using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C17 · HTML: GWL8slotTx, NV.discoCont e a corda (GWgramTick, GWgramWind, GWgramCansada).</summary>
    public sealed class RecordCabinetTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        [Test]
        public void Records_FollowTheCatalogNumbers()
        {
            Assert.AreEqual(13, C.Records.Count);
            CollectionAssert.AreEqual(new[] { "oficina", "padaria", "sala", "biblioteca", "capela" }, C.Records.Take(5));
        }

        [Test]
        public void Slot_TellsWhatIsThere()
        {
            var s = NewGameFactory.Create(C);
            s.Coins = 100;
            RecordsFlow.Order(s, C, new[] { "sala" });
            Assert.AreEqual(RecordSlotKind.Owned, RecordCabinet.Slot(s, C, "oficina"));
            Assert.AreEqual(RecordSlotKind.OnTheWay, RecordCabinet.Slot(s, C, "sala"));
            Assert.AreEqual(3, RecordCabinet.ArrivalDay(s, "sala"));
            Assert.AreEqual(RecordSlotKind.Vacant, RecordCabinet.Slot(s, C, "padaria"));
            Assert.IsNull(RecordCabinet.ArrivalDay(s, "padaria"));
            Assert.AreEqual(RecordSlotKind.NotInDemo, RecordCabinet.Slot(s, C, "capela"));
        }

        [Test]
        public void IsFull_WithTheThreeRecordsOfTheDemo()
        {
            var s = NewGameFactory.Create(C);
            Assert.AreEqual(0, RecordCabinet.CatalogCount(s));
            RecordsFlow.Open(s, new[] { "padaria", "sala" });
            Assert.AreEqual(2, RecordCabinet.CatalogCount(s));
            Assert.IsFalse(RecordCabinet.IsFull(s, C));
            RecordsFlow.Open(s, new[] { "biblioteca" });
            Assert.IsTrue(RecordCabinet.IsFull(s, C));
        }

        [Test]
        public void Spring_TiresAfterTenMinutesUntilWound()
        {
            var spring = new GramophoneSpring();
            for (var i = 0; i < 120; i++) spring.Advance(5);
            Assert.IsFalse(spring.IsTired(false), "600 s ainda não");
            spring.Advance(1);
            Assert.IsTrue(spring.IsTired(false));
            Assert.IsFalse(spring.IsTired(true), "no Aconchego não cansa");
            spring.Wind();
            Assert.IsFalse(spring.IsTired(false));
        }

        [Test]
        public void Spring_ALongFrameSpendsFiveSeconds()
        {
            var spring = new GramophoneSpring();
            spring.Advance(3600);
            Assert.AreEqual(5, spring.Elapsed);
        }
    }
}
