using Glasswright.Core.House;
using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C01, C03 · estações desligadas da casa (HTML: off() da estação).</summary>
    public sealed class StationOffTests
    {
        [Test]
        public void IsOff_TheCat_UntilAdasLetterIsRead()
        {
            var s = new GameState();
            Assert.IsTrue(StationOff.IsOff(s, RoomIds.Shop, "gato"), "de.ftue 0");
            s.Ftue = 1;
            Assert.IsFalse(StationOff.IsOff(s, RoomIds.Shop, "gato"));
        }

        [Test]
        public void IsOff_TheDispatchWall_WhileItIsEmpty()
        {
            var s = new GameState();
            Assert.IsTrue(StationOff.IsOff(s, RoomIds.Yard, "muro"));
            s.Orders["E01"] = OrderStage.Delivered;
            Assert.IsFalse(StationOff.IsOff(s, RoomIds.Yard, "muro"));
        }

        [TestCase(RoomIds.Yard, "egua")]
        [TestCase(RoomIds.Shop, "lata")]
        [TestCase(RoomIds.Workshop, "gato")]
        public void IsOff_OtherStations_AreNeverOff(string room, string station)
        {
            Assert.IsFalse(StationOff.IsOff(new GameState(), room, station));
        }
    }
}
