using Glasswright.Core.House;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C04: a hora do dia da casa (HTML: Nh, ie.hour = (n + 3) % 3; mapaRota passa a manhã para a tarde).</summary>
    public sealed class HouseHourTests
    {
        [TestCase(0, 0)]
        [TestCase(2, 2)]
        [TestCase(3, 0)]
        [TestCase(-1, 2)]
        [TestCase(4, 1)]
        public void Wrap_AnyStep_StaysInTheThreeHours(int hour, int expected)
        {
            Assert.AreEqual(expected, HouseHour.Wrap(hour));
        }

        [TestCase(HouseHour.Morning, HouseHour.Afternoon)]
        [TestCase(HouseHour.Afternoon, HouseHour.Afternoon)]
        [TestCase(HouseHour.Night, HouseHour.Night)]
        public void AfterTrip_FromTheHour_MorningTurnsAfternoon(int hour, int expected)
        {
            Assert.AreEqual(expected, HouseHour.AfterTrip(hour));
        }

        [TestCase(22, 40, 180, 40, 158)]
        [TestCase(-12, 22, 180, 22, 192)]
        [TestCase(14, 43, 180, 43, 166)]
        [TestCase(52, 31, 0, 31, 308)]
        [TestCase(100, 44, 0, 44, 260)]
        public void SunEuler_AzimuthAndElevation_GivesPitchAndYaw(double az, double el, double yawOffset, double pitch, double yaw)
        {
            var e = HouseHour.SunEuler(az, el, yawOffset);
            Assert.AreEqual(pitch, e.x, 1e-9);
            Assert.AreEqual(yaw, e.y, 1e-9);
        }
    }
}
