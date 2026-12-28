using Glasswright.Core.House;
using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C01 · a placa da porta da rua. HTML: GWaberto (A-13).</summary>
    public sealed class DoorSignTests
    {
        [Test]
        public void IsOpen_NewGame_IsClosed() => Assert.IsFalse(DoorSign.IsOpen(new GameState()));

        [TestCase(OrderStage.NotArrived, false)]
        [TestCase(OrderStage.Letter, false)]
        [TestCase(OrderStage.Accepted, true)]
        [TestCase(OrderStage.Delivered, true)]
        public void IsOpen_FollowsTheFirstAcceptedOrder(OrderStage stage, bool open)
        {
            var s = new GameState();
            s.Orders["E01"] = stage;
            Assert.AreEqual(open, DoorSign.IsOpen(s));
        }
    }
}
