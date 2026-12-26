using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>E09 · a pasta da galeria (HTML: T07, NV.pastaVestir, NV.pastaCortes, gw103_tamFechado). Os números vieram do HTML rodando.</summary>
    public sealed class GalleryFolderTests
    {
        private static readonly HtmlContent C = HtmlContent.Instance;

        // O mesmo estado do HTML de referência: E01 a E03 entregues e o V01 clássico de 48 já vendido.
        private static GameState AfterThreeOrders()
        {
            var s = NewGameFactory.Create(C);
            GlassFlow.Init(s, C);
            foreach (var e in new[] { "E01", "E02", "E03" }) s.Orders[e] = OrderStage.Delivered;
            s.CurrentOrder = null;
            s.GalleryUnlocked = true;
            s.GallerySold["V01|classico|48"] = 3;
            s.GalleryShownDesigns.Add("V01");
            return s;
        }

        private static void Stock(GameState s, double each)
        {
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, each);
        }

        [Test]
        public void New_StartsOnTheLastDesign_ClassicOf108()
        {
            var folder = new GalleryFolder(AfterThreeOrders(), C);
            CollectionAssert.AreEqual(new[] { "V01", "V02", "V03" }, folder.Designs);
            Assert.AreEqual("V03", folder.Design);
            Assert.AreEqual("classico", folder.Cut);
            Assert.AreEqual(109, folder.Pieces);
            Assert.AreEqual(110, folder.Value);
            Assert.IsTrue(folder.Premiere);
            Assert.AreEqual(1, folder.SoldOf("V01"));
            Assert.AreEqual(0, folder.SoldOf("V03"));
        }

        [Test]
        public void Designs_BuiltButNotDelivered_StaysOut()
        {
            var s = AfterThreeOrders();
            s.Orders["E05"] = OrderStage.Built;
            CollectionAssert.DoesNotContain(GalleryFolder.DesignsOf(s, C), C.OrderStainedGlass("E05"));
        }

        [Test]
        public void Sizes_OpenOnePerSale_AndTheGiantsNever()
        {
            var sizes = new GalleryFolder(AfterThreeOrders(), C).Sizes;
            CollectionAssert.AreEqual(new[] { 48, 109, 192, 300, 434, 600, 800, 1000 }, sizes.Select(x => x.Pieces));
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 1, 2, -1, -1, -1 }, sizes.Select(x => x.SalesToOpen));
            CollectionAssert.AreEqual(new[] { 55, 110, 180 }, sizes.Take(3).Select(x => x.Value));
        }

        [Test]
        public void SelectSize_Closed_ChangesNothing()
        {
            var folder = new GalleryFolder(AfterThreeOrders(), C);
            Assert.IsFalse(folder.SelectSize(300));
            Assert.IsFalse(folder.SelectSize(600));
            Assert.AreEqual(108, folder.Size);
            Assert.IsTrue(folder.SelectSize(192));
            Assert.AreEqual(192, folder.Size);
        }

        [Test]
        public void Cuts_OpenWithTheOrderThatTeachesThem()
        {
            var s = AfterThreeOrders();
            var folder = new GalleryFolder(s, C);
            Assert.AreEqual(20, GalleryFolder.Cuts.Count);
            Assert.AreEqual(FolderCutLock.Open, folder.LockOf("chumbo"));
            Assert.AreEqual(FolderCutLock.TaughtByAnOrder, folder.LockOf("estrutura"));
            Assert.AreEqual(FolderCutLock.TaughtByAnOrder, folder.LockOf("radial"));
            Assert.AreEqual(FolderCutLock.FullGame, folder.LockOf("losangos"));
            Assert.AreEqual(2, folder.OpenCuts);
            Assert.IsFalse(folder.SelectCut("radial"));
            Assert.AreEqual("classico", folder.Cut);
            s.Orders["E09"] = OrderStage.Delivered;
            Assert.AreEqual(3, folder.OpenCuts);
        }

        [Test]
        public void LeadCut_HasOneSize_AndPaysMore()
        {
            var folder = new GalleryFolder(AfterThreeOrders(), C);
            Assert.IsTrue(folder.SelectCut("chumbo"));
            Assert.IsTrue(folder.SizeIsFixed);
            Assert.AreEqual(0, folder.Sizes.Count);
            Assert.AreEqual(69, folder.Pieces);
            Assert.AreEqual(120, folder.Value);
            Assert.AreEqual(10, folder.CutBonus);
            folder.SelectDesign("V02");
            Assert.AreEqual(61, folder.Pieces);
            folder.SelectCut("classico");
            Assert.AreEqual(108, folder.Size, "o tamanho de antes volta");
            Assert.AreEqual(0, folder.CutBonus);
        }

        [Test]
        public void Radial_BiggestSize_IsOnlyInTheFullGame()
        {
            var s = AfterThreeOrders();
            s.Orders["E09"] = OrderStage.Delivered;
            for (var i = 0; i < 9; i++) s.GallerySold["V02|classico|" + i] = 4;
            var folder = new GalleryFolder(s, C);
            Assert.IsTrue(folder.SelectSize(432));
            folder.SelectCut("radial");
            Assert.AreEqual(FolderSize.FullGame, folder.Sizes.Last().SalesToOpen);
            Assert.AreEqual(60, folder.Size, "o equivalente ao 432 está fechado");
        }

        [Test]
        public void Copy_PaysSixtyPercent()
        {
            var folder = new GalleryFolder(AfterThreeOrders(), C);
            folder.SelectDesign("V01");
            folder.SelectSize(48);
            Assert.IsTrue(folder.Copy);
            Assert.AreEqual(27, folder.Value);
        }

        [Test]
        public void Glass_SaysHowToGetWhatIsMissing()
        {
            var s = AfterThreeOrders();
            var folder = new GalleryFolder(s, C);
            Stock(s, 5);
            Assert.AreEqual(FolderGlass.Enough, folder.Glass);
            Stock(s, 0);
            Assert.AreEqual(FolderGlass.BuyAtTheShop, folder.Glass);
            Assert.IsFalse(folder.CanTake);
            s.GlassCoAccount = true;
            s.Mail.Clear();
            s.Coins = folder.MissingCost - 1;
            Assert.AreEqual(FolderGlass.TooExpensive, folder.Glass);
            s.Coins = folder.MissingCost;
            Assert.AreEqual(FolderGlass.CanOrder, folder.Glass);
            Assert.IsTrue(folder.CanTake);
            s.GlassMode = GlassMode.Off;
            Assert.AreEqual(FolderGlass.NotCounted, folder.Glass);
        }

        [Test]
        public void Take_OrdersOnlyWhatIsMissing()
        {
            var s = AfterThreeOrders();
            Stock(s, 0);
            s.GlassCoAccount = true;
            s.Mail.Clear();
            s.Coins = 500;
            var folder = new GalleryFolder(s, C);
            var cost = folder.MissingCost;
            Assert.AreEqual(TakeResult.OrderedGlassToRack, folder.Take());
            Assert.AreEqual(500 - cost, s.Coins);
            Assert.AreEqual(1, s.BoardRack.Count);

            Stock(s, 5);
            Assert.AreEqual(TakeResult.Duplicate, folder.Take());
            folder.SelectDesign("V02");
            Assert.AreEqual(TakeResult.OnTable, folder.Take());
        }

        [Test]
        public void RackFull_CannotTake()
        {
            var s = AfterThreeOrders();
            Stock(s, 5);
            for (var i = 0; i < GalleryFlow.RackCapacity; i++) s.BoardRack.Add(new GalleryBoard { StainedGlass = "V0" + i, Cut = "x", Scale = "real" });
            Assert.IsFalse(new GalleryFolder(s, C).CanTake);
        }

        [Test]
        public void AdasNote_IsReadOnTheFirstDayOnly()
        {
            var s = AfterThreeOrders();
            Assert.IsTrue(new GalleryFolder(s, C).ReadAdasNote());
            Assert.IsTrue(new GalleryFolder(s, C).ReadAdasNote());
            s.Day++;
            Assert.IsFalse(new GalleryFolder(s, C).ReadAdasNote());
        }
    }
}
