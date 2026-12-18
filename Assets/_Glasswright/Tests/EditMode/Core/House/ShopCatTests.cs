using Glasswright.Core.House;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C01 · o gato da loja muda de lugar com a hora (HTML: catSync, CASA-05).</summary>
    public sealed class ShopCatTests
    {
        [TestCase(-1, 0)]
        [TestCase(HouseHour.Morning, ShopCat.Counter)]
        [TestCase(HouseHour.Afternoon, ShopCat.SunPool)]
        [TestCase(HouseHour.Night, ShopCat.Lamp)]
        [TestCase(5, ShopCat.Lamp)]
        public void Spot_ByHour_CounterSunPoolLamp_Clamped(int hour, int expected)
        {
            Assert.AreEqual(expected, ShopCat.Spot(hour));
        }
    }
}
