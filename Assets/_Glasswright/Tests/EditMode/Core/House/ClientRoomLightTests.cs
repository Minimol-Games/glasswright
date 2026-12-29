using Glasswright.Core.House;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C04, C07 · a luz do cômodo do cliente por hora (HTML: Wo() e O_).</summary>
    public sealed class ClientRoomLightTests
    {
        private const string Kitchen = "cozinha";
        private const string Parlour = "sala";

        [Test]
        public void Sun_ThroughTheBrokenWindow_IsWeakerAtNight()
        {
            Assert.AreEqual(7.5, ClientRoomLight.Sun(HouseHour.Morning), 1e-9, "5 · 1,5");
            Assert.AreEqual(7.5, ClientRoomLight.Sun(HouseHour.Afternoon), 1e-9);
            Assert.AreEqual(2.4, ClientRoomLight.Sun(HouseHour.Night), 1e-9, "1,2 · 2");
            Assert.AreEqual(new double2(15, 36), ClientRoomLight.SunDirection(HouseHour.Afternoon));
        }

        [TestCase(HouseHour.Afternoon, ClientRoomMode.Visit, Parlour, 0.7 * 2.6)]
        [TestCase(HouseHour.Afternoon, ClientRoomMode.Visit, Kitchen, 0.7 * 2.6 * 1.6)]
        [TestCase(HouseHour.Afternoon, ClientRoomMode.Measure, Parlour, 0.7)]
        [TestCase(HouseHour.Afternoon, ClientRoomMode.Covered, Kitchen, 0.7 * 1.25 * 1.6)]
        [TestCase(HouseHour.Night, ClientRoomMode.Visit, Parlour, 0.22 * 2.6)]
        public void Sky_FollowsTheHourTheStepAndTheRoom(int hour, ClientRoomMode mode, string room, double expected)
        {
            Assert.AreEqual(expected, ClientRoomLight.Sky(hour, mode, room), 1e-9);
        }

        [TestCase(HouseHour.Morning, ClientRoomMode.Visit, Parlour, 0.5)]
        [TestCase(HouseHour.Afternoon, ClientRoomMode.Visit, Kitchen, 1.1)]
        [TestCase(HouseHour.Night, ClientRoomMode.Covered, Kitchen, 5.5)]
        [TestCase(HouseHour.Night, ClientRoomMode.Revealed, Kitchen, 5)]
        public void Fire_IsStrongerAtNight_AndInTheKitchenBeforeTheReveal(int hour, ClientRoomMode mode, string room, double expected)
        {
            Assert.AreEqual(expected, ClientRoomLight.Fire(hour, mode, room), 1e-9);
        }

        [Test]
        public void Bounce_OnlyInTheKitchen_UntilTheReveal()
        {
            Assert.AreEqual(2.2, ClientRoomLight.Bounce(ClientRoomMode.Measure, Kitchen), 1e-9);
            Assert.AreEqual(0, ClientRoomLight.Bounce(ClientRoomMode.Revealed, Kitchen), 1e-9);
            Assert.AreEqual(0, ClientRoomLight.Bounce(ClientRoomMode.Visit, Parlour), 1e-9);
        }

        [Test]
        public void Backdrop_IsBrighterThanWhiteByDay_AndDarkAtNight()
        {
            Assert.AreEqual(1.56, ClientRoomLight.Backdrop(HouseHour.Afternoon).x, 1e-9, "1,3 · 1,2");
            Assert.AreEqual(1.625, ClientRoomLight.Backdrop(HouseHour.Morning).z, 1e-9, "1,3 · 1,25");
            Assert.AreEqual(0.264, ClientRoomLight.Backdrop(HouseHour.Night).y, 1e-9, "0,22 · 1,2");
        }

        [Test]
        public void Ember_GlowsBrighterThanWhiteAtNight()
        {
            var day = ClientRoomLight.Ember(HouseHour.Afternoon);
            Assert.AreEqual(0.268, day.x, 1e-9);
            Assert.AreEqual(0.14, day.y, 1e-9);
            Assert.AreEqual(0.082, day.z, 1e-9);
            Assert.AreEqual(1.5, ClientRoomLight.Ember(HouseHour.Night).x, 1e-9);
        }
    }
}
