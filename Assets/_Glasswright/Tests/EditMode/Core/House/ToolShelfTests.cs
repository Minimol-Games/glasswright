using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>E05 · as ferramentas da Ada (HTML: SCR.ferr; os casos são os da tela original rodando).</summary>
    public sealed class ToolShelfTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState NewGame() => NewGameFactory.Create(C);

        // O pano na prateleira, a lupa nova e os montes pela forma pagos.
        private static GameState WithTools()
        {
            var s = NewGame();
            s.OwnedTools.AddRange(new[] { "L04", "L05", "L02" });
            s.NewTools.Add("L04");
            s.Package.Add("L02");
            return s;
        }

        [Test]
        public void Open_NewGame_ShowsOnlyAdasKit()
        {
            var shelf = new ToolShelf(NewGame(), C);
            CollectionAssert.AreEqual(ToolShelf.Kit, shelf.Tools);
            Assert.AreEqual(ToolShelf.LightTable, shelf.Selected);
            Assert.AreEqual(3, shelf.OwnedCount);
            Assert.AreEqual(5, shelf.MissingCount);
            Assert.IsFalse(shelf.CanGoToTheShop, "a Glass Co. ainda não abriu");
            CollectionAssert.IsEmpty(shelf.Lessons);
        }

        [Test]
        public void IsAtTheWorkshop_OnlyWhatWasBoughtAndHasArrived()
        {
            var s = WithTools();
            Assert.IsTrue(ToolShelf.IsAtTheWorkshop(s, "L04"));
            Assert.IsFalse(ToolShelf.IsAtTheWorkshop(s, "L02"), "no pacote de amanhã");
            Assert.IsFalse(ToolShelf.IsAtTheWorkshop(s, "L01"), "não foi comprada");
            s.Package.Clear();
            s.PackagesMailed.Add("L02");
            Assert.IsFalse(ToolShelf.IsAtTheWorkshop(s, "L02"), "fechada na correspondência");
            s.PackagesMailed.Clear();
            Assert.IsTrue(ToolShelf.IsAtTheWorkshop(s, "L02"));
        }

        [Test]
        public void Tools_PutWhatIsOnTheWayLast()
        {
            var shelf = new ToolShelf(WithTools(), C);
            CollectionAssert.AreEqual(
                new[] { ToolShelf.LightTable, ToolShelf.LeadFilter, ToolShelf.AgainstTheLight, "L05", "L04", "L02" }, shelf.Tools);
            Assert.AreEqual(5, shelf.OwnedCount);
            Assert.AreEqual(2, shelf.MissingCount);
            Assert.AreEqual(ToolShelfState.OnTheWay, shelf.StateOf("L02"));
        }

        [Test]
        public void Open_StartsAtTheNewTool_WhichStaysNewUntilChosenAgain()
        {
            var s = WithTools();
            var shelf = new ToolShelf(s, C);
            Assert.AreEqual("L04", shelf.Selected);
            Assert.AreEqual(ToolShelfState.New, shelf.StateOf("L04"));
            shelf.Select("L05");
            shelf.Select("L04");
            Assert.AreEqual(ToolShelfState.Owned, shelf.StateOf("L04"));
            CollectionAssert.IsEmpty(s.NewTools);
        }

        [Test]
        public void Open_AtATool_OnlyIfItIsThere()
        {
            Assert.AreEqual("L02", new ToolShelf(WithTools(), C, "L02").Selected);
            Assert.AreEqual("L04", new ToolShelf(WithTools(), C, "L03").Selected, "a que falta não aparece");
        }

        [Test]
        public void Move_WalksTheGridAndStopsAtTheEnds()
        {
            var shelf = new ToolShelf(WithTools(), C, ToolShelf.LightTable);
            shelf.Move(-1, 0);
            Assert.AreEqual(ToolShelf.LightTable, shelf.Selected);
            shelf.Move(0, -1);
            Assert.AreEqual(ToolShelf.LightTable, shelf.Selected);
            shelf.Move(0, 1);
            Assert.AreEqual("L04", shelf.Selected);
            shelf.Move(0, 1);
            Assert.AreEqual("L02", shelf.Selected, "para baixo sem linha vai à última");
            shelf.Move(1, 0);
            Assert.AreEqual("L02", shelf.Selected);
            shelf.Move(0, -1);
            Assert.AreEqual(ToolShelf.LeadFilter, shelf.Selected);
        }

        [TestCase("L04", "mesa.lupa", "comprada", "desligada")]
        [TestCase("L03", "mesa.localizador", "comprado", "desligado")]
        [TestCase("L01", "mesa.bandejas", "compradas", "desligadas")]
        [TestCase("L02", "mesa.bandejas", "compradas", "desligadas")]
        [TestCase(ToolShelf.LightTable, "mesa.luz", "ligada", "desligada")]
        public void Toggle_ChangesTheTableOption(string tool, string option, string on, string off)
        {
            var s = NewGame();
            s.OwnedTools.AddRange(new[] { "L01", "L02", "L03", "L04" });
            s.Options[option] = on;
            var shelf = new ToolShelf(s, C, tool);
            Assert.IsTrue(shelf.InUse(tool));
            Assert.IsTrue(shelf.Toggle());
            Assert.AreEqual(off, s.Options[option]);
            Assert.IsFalse(shelf.InUse(tool));
            Assert.IsTrue(shelf.Toggle());
            Assert.AreEqual(on, s.Options[option]);
        }

        [TestCase("L05")]
        [TestCase("L02")]
        [TestCase(ToolShelf.LeadFilter)]
        [TestCase(ToolShelf.AgainstTheLight)]
        public void Toggle_WithNothingToPutAway_DoesNothing(string tool)
        {
            var shelf = new ToolShelf(WithTools(), C, tool);
            Assert.IsFalse(shelf.CanToggle, "a que está a caminho e as sem opção não se guardam");
            Assert.IsFalse(shelf.Toggle());
        }

        [Test]
        public void ParcelInTheMail_IsStillOnTheWay()
        {
            var s = WithTools();
            s.Package.Clear();
            s.PackagesMailed.Add("L02");
            var shelf = new ToolShelf(s, C);
            Assert.AreEqual(ToolShelfState.OnTheWay, shelf.StateOf("L02"));
            Assert.IsTrue(shelf.IsInTheMail("L02"));
        }

        [Test]
        public void Shop_OpensWithADelivery_AndClosesWhenNothingIsMissing()
        {
            var s = WithTools();
            s.Mail.Clear();
            s.Orders["E01"] = OrderStage.Delivered;
            var shelf = new ToolShelf(s, C);
            Assert.IsTrue(shelf.CanGoToTheShop);
            s.OwnedTools.AddRange(new[] { "L01", "L03" });
            Assert.IsTrue(shelf.ShopOpen);
            Assert.IsFalse(shelf.CanGoToTheShop);
        }

        [Test]
        public void Lessons_AreTheCardsSeen_InTheShelfOrder()
        {
            var s = NewGame();
            s.ToolCardsSeen.UnionWith(new[] { "sugerir", "borda", "referencia" });
            CollectionAssert.AreEqual(new[] { "referencia", "borda", "sugerir" }, new ToolShelf(s, C).Lessons);
        }
    }
}
