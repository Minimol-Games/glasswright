using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C03 · o pátio conforme a encomenda (HTML: We.sync, hLoad, NV.galCaixoteVis e a carga da charrete).</summary>
    public sealed class YardSceneTests
    {
        [TestCase(PanelsLocation.None, CratePlace.Open, false, false)]
        [TestCase(PanelsLocation.Table, CratePlace.Open, false, false)]
        [TestCase(PanelsLocation.Yard, CratePlace.Open, false, true)]
        [TestCase(PanelsLocation.Crate, CratePlace.Closed, true, false)]
        [TestCase(PanelsLocation.Cart, CratePlace.OnCart, true, false)]
        [TestCase(PanelsLocation.Installed, CratePlace.Open, false, false)]
        public void Of_Order_FollowsThePanels(PanelsLocation panels, CratePlace crate, bool marked, bool easel)
        {
            var scene = YardScene.Of(new GameState { Panels = panels });
            Assert.AreEqual(crate, scene.Crate);
            Assert.AreEqual(marked, scene.CrateMarked);
            Assert.AreEqual(easel, scene.PanelsOnEasel);
            Assert.IsNull(scene.CargoFamily);
            Assert.IsTrue(scene.CartHere);
        }

        [TestCase(PanelsLocation.None, CratePlace.Closed, false)]
        [TestCase(PanelsLocation.Table, CratePlace.Closed, false)]
        [TestCase(PanelsLocation.Yard, CratePlace.Open, false)]
        [TestCase(PanelsLocation.Cart, CratePlace.OnCart, true)]
        public void Of_BathCrate_WaitsClosed_UnlessAnOrderUsesTheCrate(PanelsLocation panels, CratePlace crate, bool marked)
        {
            var s = new GameState { Panels = panels, ActiveBoard = new GalleryBoard { Stage = BoardStage.Crate } };
            var scene = YardScene.Of(s);
            Assert.AreEqual(crate, scene.Crate);
            Assert.AreEqual(marked, scene.CrateMarked, "o de Bath não tem o FRÁGIL nem os pregos");
        }

        [Test]
        public void Of_BathCrateLoaded_IsOnTheCart_AndLeavesWithIt()
        {
            var s = new GameState { ActiveBoard = new GalleryBoard { Stage = BoardStage.Crate } };
            Assert.AreEqual(CratePlace.OnCart, YardScene.Of(s, bathCrateLoaded: true).Crate);
            var gone = YardScene.Of(s, cartLeft: true);
            Assert.AreEqual(CratePlace.Gone, gone.Crate);
            Assert.IsFalse(gone.CartHere);
        }

        [Test]
        public void Of_BoardStillOnTheTable_LeavesTheCrateOpen()
        {
            var s = new GameState { ActiveBoard = new GalleryBoard { Stage = BoardStage.Built } };
            Assert.AreEqual(CratePlace.Open, YardScene.Of(s).Crate);
        }

        [Test]
        public void Of_Cargo_ShowsTheFamilyWithMostGlass_TheFirstOnATie()
        {
            var s = new GameState { Glass = new GlassState { Cargo = new GlassAmounts().Set("az", 0.4).Set("rb", 0.8).Set("vd", 0.8) } };
            Assert.AreEqual("rb", YardScene.Of(s).CargoFamily, "HTML: c[k] > bv");
            s.Glass.Cargo = null;
            Assert.IsNull(YardScene.Of(s).CargoFamily);
        }
    }
}
