using Glasswright.Core.House;
using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C06 · os lençóis cobrem estações da loja e da oficina (HTML: NV.SHEETS, de.sheets).</summary>
    public sealed class DustSheetsTests
    {
        [TestCase("vit", RoomIds.Shop)]
        [TestCase("quadro", RoomIds.Shop)]
        [TestCase("mem", RoomIds.Shop)]
        [TestCase("mesa", RoomIds.Workshop)]
        [TestCase("cav", RoomIds.Workshop)]
        public void Room_OfEachSheet_IsTheHtmlRoom(string station, string room)
        {
            Assert.AreEqual(room, DustSheets.Room(station));
        }

        [Test]
        public void IsCovered_FollowsTheStateOnlyInTheSheetsRoom()
        {
            var s = new GameState();
            s.Sheets["quadro"] = 1;
            s.Sheets["mesa"] = 0;

            Assert.IsTrue(DustSheets.IsCovered(s, RoomIds.Shop, "quadro"), "quadro da loja");
            Assert.IsFalse(DustSheets.IsCovered(s, RoomIds.Workshop, "quadro"), "o quadro de ferramentas não tem lençol");
            Assert.IsFalse(DustSheets.IsCovered(s, RoomIds.Workshop, "mesa"), "mesa já descoberta");
            Assert.IsFalse(DustSheets.IsCovered(s, RoomIds.Shop, "vit"), "sem registro, descoberto");
            Assert.IsFalse(DustSheets.IsCovered(s, RoomIds.Shop, "gato"), "o gato nunca tem lençol");
        }
    }
}
