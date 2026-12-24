using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.House;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C10 · a folha que o cliente comenta na entrega (HTML: GW10folhaFala).</summary>
    public sealed class SheetRemarkTests
    {
        [TestCase(new int[0], null)]
        [TestCase(new[] { 0, 0, 1 }, 0)]
        [TestCase(new[] { 1, 1, 0 }, 1)]
        [TestCase(new[] { 2, 2, 1 }, 2)]
        [TestCase(new[] { 0, 1 }, 0)]
        [TestCase(new[] { 1, 2 }, 1)]
        [TestCase(new[] { 0, 1, 2 }, 0)]
        public void For_TheMostUsedSheet(int[] picks, int? expected)
        {
            var families = (ColorFamily[])System.Enum.GetValues(typeof(ColorFamily));
            var sheets = picks.Select((s, i) => (s, i)).ToDictionary(p => families[p.i], p => p.s);
            Assert.AreEqual(expected, SheetRemark.For(sheets));
        }

        [Test]
        public void For_NoRecord_SaysNothing() => Assert.IsNull(SheetRemark.For(null as IReadOnlyDictionary<ColorFamily, int>));
    }
}
