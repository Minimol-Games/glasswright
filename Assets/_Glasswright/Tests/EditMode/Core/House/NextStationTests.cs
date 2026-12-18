using Glasswright.Core.House;
using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// O marcador do próximo passo na casa (HTML: Sw escolhe cômodo e estação; Q_ troca pela porta quando a estação
    /// fica noutro cômodo; ev o põe sobre ela).
    /// </summary>
    public sealed class NextStationTests
    {
        private static GameState Accepted(PanelsLocation panels = PanelsLocation.None, bool measured = true, bool installed = false) =>
            new GameState { Accepted = true, Measured = measured, Panels = panels, Installed = installed };

        [Test]
        public void Target_NothingAcceptedNorMail_HasNoMarker()
        {
            Assert.IsNull(NextStation.Target(new GameState(), RoomIds.Shop));
            Assert.IsNull(NextStation.InRoom(new GameState(), RoomIds.Workshop));
        }

        [Test]
        public void Target_UnreadMail_PointsToTheMail()
        {
            var s = new GameState();
            s.Mail.Add(new MailItem());
            Assert.AreEqual((RoomIds.Shop, "cor"), NextStation.Target(s, RoomIds.Shop));

            var accepted = Accepted();
            accepted.Mail.Add(new MailItem());
            Assert.AreEqual((RoomIds.Shop, "cor"), NextStation.Target(accepted, RoomIds.Shop), "carta nova vence a encomenda");
            accepted.MailDone = true;
            Assert.AreEqual((RoomIds.Workshop, "mesa"), NextStation.Target(accepted, RoomIds.Shop), "carta lida segue a encomenda");
        }

        [Test]
        public void Target_MailReadButNotAccepted_PointsToTheMail()
        {
            var s = new GameState { MailDone = true };
            s.Mail.Add(new MailItem());
            Assert.AreEqual((RoomIds.Shop, "cor"), NextStation.Target(s, RoomIds.Shop));
        }

        [TestCase(PanelsLocation.None, RoomIds.Workshop, "mesa")]
        [TestCase(PanelsLocation.Table, RoomIds.Workshop, "cav")]
        [TestCase(PanelsLocation.Yard, RoomIds.Yard, "caixote")]
        [TestCase(PanelsLocation.Crate, RoomIds.Yard, "caixote")]
        public void Target_AcceptedAndMeasured_FollowsThePanels(PanelsLocation panels, string room, string station)
        {
            Assert.AreEqual((room, station), NextStation.Target(Accepted(panels), RoomIds.Shop));
        }

        [Test]
        public void Target_NotMeasured_PointsToTheStreetDoor()
        {
            Assert.AreEqual((RoomIds.Shop, "porta"), NextStation.Target(Accepted(measured: false), RoomIds.Yard));
        }

        [Test]
        public void Target_OnTheCart_GateFromTheYardElseStreetDoor()
        {
            Assert.AreEqual((RoomIds.Yard, "portao"), NextStation.Target(Accepted(PanelsLocation.Cart), RoomIds.Yard));
            Assert.AreEqual((RoomIds.Shop, "porta"), NextStation.Target(Accepted(PanelsLocation.Cart), RoomIds.Workshop));
        }

        [Test]
        public void Target_Installed_PointsToTheMemoryWall()
        {
            Assert.AreEqual((RoomIds.Shop, "mem"), NextStation.Target(Accepted(PanelsLocation.Installed, installed: true), RoomIds.Yard));
        }

        [TestCase(RoomIds.Shop, "ofi")]
        [TestCase(RoomIds.Workshop, "mesa")]
        [TestCase(RoomIds.Yard, "oficina")]
        public void InRoom_StationElsewhere_PointsToTheDoorThatLeadsThere(string current, string expected)
        {
            Assert.AreEqual(expected, NextStation.InRoom(Accepted(), current));
        }

        [TestCase(RoomIds.Shop, "ofi")]
        [TestCase(RoomIds.Workshop, "patio")]
        [TestCase(RoomIds.Yard, "caixote")]
        public void InRoom_PanelsInTheYard_WalksThroughTheWorkshop(string current, string expected)
        {
            Assert.AreEqual(expected, NextStation.InRoom(Accepted(PanelsLocation.Yard), current));
        }
    }
}
