using System.Linq;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C16 · as vagas da parede de memórias. HTML: ln("memorias"), NV.wallAt e o rótulo das vagas vazias.</summary>
    public sealed class MemoryWallTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState Delivered(params string[] orders)
        {
            var s = new GameState();
            foreach (var id in orders)
            {
                s.Orders[id] = OrderStage.Delivered;
                s.Wall.Add(new WallItem { IsPhoto = C.IsCityOrder(id), OrderId = id });
            }
            return s;
        }

        [Test]
        public void ItemAt_PhotosGoAboveAndLettersBelow_InTheOrderTheyCame()
        {
            var s = Delivered("E01", "E03", "E02");
            CollectionAssert.AreEqual(new[] { "E01", "E02", null, "E03", null, null },
                Enumerable.Range(0, MemoryWall.SlotCount).Select(k => MemoryWall.ItemAt(s, k)?.OrderId));
        }

        [Test]
        public void ExpectedOrder_NamesOnlyAnOrderWhoseLetterArrived()
        {
            var s = Delivered("E01");
            Assert.IsNull(MemoryWall.ExpectedOrder(s, C, 1), "sem carta: ainda por chegar");
            s.Orders["E02"] = OrderStage.Letter;
            Assert.AreEqual("E02", MemoryWall.ExpectedOrder(s, C, 1));
            Assert.IsNull(MemoryWall.ExpectedOrder(s, C, 2), "a E05 ainda não chegou");
            Assert.IsNull(MemoryWall.ExpectedOrder(s, C, 0), "a vaga já tem a foto");
            s.Orders["E03"] = OrderStage.Accepted;
            Assert.AreEqual("E03", MemoryWall.ExpectedOrder(s, C, 3));
        }

        [Test]
        public void ExpectedOrder_DeliveredLetterNotReadYet_MovesToTheNextOrder()
        {
            // HTML: pend tira as entregues; a E03 entregue sem o agradecimento lido deixa a vaga para a E06.
            var s = new GameState();
            s.Orders["E03"] = OrderStage.Delivered;
            s.Orders["E06"] = OrderStage.Letter;
            Assert.AreEqual("E06", MemoryWall.ExpectedOrder(s, C, 3));
        }

        [Test]
        public void PhotoSlotOf_FindsOnlyPhotos()
        {
            var s = Delivered("E01", "E03", "E05");
            Assert.AreEqual(1, MemoryWall.PhotoSlotOf(s, "E05"));
            Assert.AreEqual(-1, MemoryWall.PhotoSlotOf(s, "E03"), "é carta");
            Assert.AreEqual(-1, MemoryWall.PhotoSlotOf(s, "E02"));
        }

        [Test]
        public void LatestSlot_IsTheLastItemPinned()
        {
            Assert.AreEqual(-1, MemoryWall.LatestSlot(new GameState()));
            Assert.AreEqual(0, MemoryWall.LatestSlot(Delivered("E01")));
            Assert.AreEqual(3, MemoryWall.LatestSlot(Delivered("E01", "E02", "E03")));
        }
    }
}
