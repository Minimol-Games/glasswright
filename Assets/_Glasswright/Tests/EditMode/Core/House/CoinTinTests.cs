using Glasswright.Core.House;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C01 · a pilha de moedas da lata (HTML: lataSync, CASA-04: 0, 5, 11 ou 18 moedas pelo saldo).</summary>
    public sealed class CoinTinTests
    {
        [TestCase(-5, 0)]
        [TestCase(0, 0)]
        [TestCase(1, 5)]
        [TestCase(39, 5)]
        [TestCase(40, 11)]
        [TestCase(119, 11)]
        [TestCase(120, 18)]
        [TestCase(595, 18)]
        public void VisibleCoins_ByBalance_ThreeSizesOfPile(int coins, int expected)
        {
            Assert.AreEqual(expected, CoinTin.VisibleCoins(coins));
        }
    }
}
