using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Tools;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench.Tools
{
    /// <summary>
    /// D08 · a barra de ferramentas da mesa e o Estojo (HTML: R1, z5, f.disponivel, ferrSt, gw103_barraExtra,
    /// gw103_estojo).
    /// </summary>
    public sealed class BenchToolbarTests
    {
        private static readonly Dictionary<string, int> Prices = new Dictionary<string, int>
        {
            { "L01", 110 }, { "L02", 90 }, { "L03", 150 }, { "L04", 80 }, { "L05", 60 },
        };

        private static BenchToolbarSetup Setup(int level = 0) =>
            new BenchToolbarSetup { Level = level, Price = id => Prices[id] };

        private static List<BenchTool> Tools(IEnumerable<ToolbarButton> b) => b.Select(x => x.Tool).ToList();

        [Test]
        public void Buttons_LevelZero_BorderThenTheLockedShopTools()
        {
            var b = BenchToolbar.Buttons(Setup());
            CollectionAssert.AreEqual(new[] { BenchTool.Border, BenchTool.Locator, BenchTool.Magnifier }, Tools(b));
            Assert.IsFalse(b[0].Locked);
            Assert.IsTrue(b[1].Locked);
            Assert.AreEqual(150, b[1].Price);
            Assert.AreEqual(ToolStoreStatus.Missing, b[1].Status);
            Assert.AreEqual(80, b[2].Price);
        }

        [Test]
        public void Buttons_ByLevel_SpreadAndGatherAtOneLeadAndPilesAtTwo()
        {
            CollectionAssert.AreEqual(new[] { BenchTool.Border, BenchTool.Spread, BenchTool.Gather },
                Tools(BenchToolbar.Buttons(Setup(1)).Where(x => !x.Locked)));
            CollectionAssert.AreEqual(
                new[] { BenchTool.Border, BenchTool.Spread, BenchTool.Gather, BenchTool.Lead, BenchTool.Piles },
                Tools(BenchToolbar.Buttons(Setup(5)).Where(x => !x.Locked)));
        }

        [Test]
        public void Buttons_FullOrder_AsTheHtmlBar()
        {
            var s = Setup(2);
            s.ReferenceOn = true;
            s.Cleaning = true;
            s.Owned = new[] { "L03", "L04" };
            CollectionAssert.AreEqual(new[]
            {
                BenchTool.Border, BenchTool.Reference, BenchTool.Spread, BenchTool.Gather, BenchTool.Lead,
                BenchTool.Piles, BenchTool.Locator, BenchTool.Magnifier, BenchTool.Cloth,
            }, Tools(BenchToolbar.Buttons(s)));
            Assert.IsFalse(BenchToolbar.Buttons(s).Any(x => x.Locked));
        }

        [Test]
        public void Buttons_ClothIgnoresTheLevel()
        {
            var s = Setup();
            s.Cleaning = true;
            CollectionAssert.Contains(Tools(BenchToolbar.Buttons(s)), BenchTool.Cloth);
        }

        [Test]
        public void Buttons_OptionAlways_ToolWithoutBuying()
        {
            var s = Setup();
            s.Magnifier = ToolAccess.Always;
            var b = BenchToolbar.Buttons(s);
            Assert.IsFalse(b.Single(x => x.Tool == BenchTool.Magnifier).Locked);
            Assert.IsTrue(b.Single(x => x.Tool == BenchTool.Locator).Locked);
        }

        [Test]
        public void Buttons_OptionNever_LockedEvenIfBought()
        {
            // HTML: disponivel é falso com a opção desligada; a barra extra põe a tranca.
            var s = Setup();
            s.Locator = ToolAccess.Never;
            s.Owned = new[] { "L03" };
            Assert.IsTrue(BenchToolbar.Buttons(s).Single(x => x.Tool == BenchTool.Locator).Locked);
        }

        [Test]
        public void Buttons_WithoutCoins_NoLockedButtons()
        {
            var s = Setup();
            s.Coins = false;
            CollectionAssert.AreEqual(new[] { BenchTool.Border }, Tools(BenchToolbar.Buttons(s)));
        }

        [Test]
        public void Status_BoughtToday_ArrivesTomorrow()
        {
            var s = Setup();
            s.Owned = new[] { "L03" };
            s.Package = new[] { "L03" };
            Assert.AreEqual(ToolStoreStatus.Arriving, BenchToolbar.Status("L03", s));
            Assert.AreEqual(ToolStoreStatus.Missing, BenchToolbar.Status("L04", s));
            s.Package = new string[0];
            Assert.AreEqual(ToolStoreStatus.Owned, BenchToolbar.Status("L03", s));
        }

        [Test]
        public void Kit_TwelveRows_ShopRowsWithTheirStatus()
        {
            var s = Setup();
            s.Owned = new[] { "L01", "L03" };
            s.Package = new[] { "L03" };
            var kit = BenchToolbar.Kit(s);
            CollectionAssert.AreEqual(BenchToolbar.KitIds, kit.Select(r => r.Id));
            Assert.IsTrue(kit[0].FromKit);
            Assert.IsFalse(kit[0].InStore);
            Assert.AreEqual(("L01", ToolStoreStatus.Owned), (kit[6].StoreId, kit[6].Status));
            Assert.IsFalse(kit[6].InStore);
            Assert.AreEqual(("L02", ToolStoreStatus.Missing, 90), (kit[7].StoreId, kit[7].Status, kit[7].Price));
            Assert.IsTrue(kit[7].InStore);
            Assert.AreEqual(ToolStoreStatus.Arriving, kit[9].Status);
            Assert.AreEqual("L04", kit[10].StoreId);
            Assert.IsTrue(kit[11].FromKit);
        }
    }
}
