using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>
    /// B11 · ramos do próximo passo que a jogada automática não visita (ela usa atalho de vidro e não tem carta guardada).
    /// HTML: NV.proximoPasso (L24036) e o embrulho do vidro (L24373). Os ramos visitados estão em GuidanceTraceTests.
    /// </summary>
    public sealed class GuidanceRulesTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState WithCurrent(string orderId, bool measured, bool built, PanelsLocation panels)
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            s.Orders[orderId] = built ? OrderStage.Built : measured ? OrderStage.Measured : OrderStage.Accepted;
            s.CurrentOrder = orderId;
            s.Accepted = true;
            s.Measured = measured;
            s.Built = built;
            s.Panels = panels;
            return s;
        }

        private static NextStepKind Step(GameState s) => GuidanceRules.NextStep(s, C).Kind;

        [TestCase("E03", NextStepKind.PackAndShip)]   // por carta
        [TestCase("E01", NextStepKind.PackAndLoad)]   // presencial
        public void PanelsInYard_PackDependsOnOrderKind(string order, NextStepKind expected)
        {
            Assert.AreEqual(expected, Step(WithCurrent(order, true, true, PanelsLocation.Yard)));
        }

        [TestCase("E03", NextStepKind.DispatchWithTobin)]
        [TestCase("E01", NextStepKind.InstallWindow)]
        public void PanelsOnCart_DispatchOrInstall(string order, NextStepKind expected)
        {
            Assert.AreEqual(expected, Step(WithCurrent(order, true, true, PanelsLocation.Cart)));
        }

        [Test]
        public void GalleryCrateInYard_ShipsGalleryFirst()
        {
            var s = WithCurrent("E01", true, true, PanelsLocation.Yard);
            s.ActiveBoard = new GalleryBoard { StainedGlass = "V02", Stage = BoardStage.Crate };
            Assert.AreEqual(NextStepKind.ShipGalleryCrateFirst, Step(s));
        }

        [Test]
        public void AcceptedWithoutGlass_NotMeasured_NoCoins_EarnInGallery()
        {
            var s = WithCurrent("E03", false, false, PanelsLocation.None);
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            s.Glass.AcceptedWithoutGlass = "E03";
            Assert.AreEqual(NextStepKind.EarnInGallery, Step(s));
        }

        [Test]
        public void AcceptedWithoutGlass_WithCoins_MeasureAndBuyThenBuy()
        {
            var s = WithCurrent("E01", false, false, PanelsLocation.None);
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            s.Glass.AcceptedWithoutGlass = "E01";
            s.Coins = 999;
            Assert.AreEqual(NextStepKind.MeasureAndBuyGlass, Step(s));
            s.Measured = true;
            Assert.AreEqual(NextStepKind.BuyMissingGlass, Step(s));
        }

        [Test]
        public void AcceptedWithoutGlass_GlassOrdered_WaitsForTheCart()
        {
            var s = WithCurrent("E01", false, false, PanelsLocation.None);
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            s.Glass.AcceptedWithoutGlass = "E01";
            s.Glass.Ordered = new GlassAmounts().Set("am", 1);
            Assert.AreEqual(NextStepKind.MeasureGlassArrivesTomorrow, Step(s));
            s.Measured = true;
            Assert.AreEqual(NextStepKind.TurnPageCartBringsGlass, Step(s));
            s.Glass.Cargo = new GlassAmounts().Set("am", 1);
            Assert.AreEqual(NextStepKind.UnloadCart, Step(s));
        }

        [Test]
        public void GuardedLetter_StepsFollowTheGlass()
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            s.Orders["E03"] = OrderStage.Letter;
            s.Glass.Guarded.Add("E03");
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);

            Assert.AreEqual(NextStepKind.EarnInGallery, Step(s));
            s.Coins = 999;
            Assert.AreEqual(NextStepKind.BuyMissingGlass, Step(s));
            s.Glass.Ordered = new GlassAmounts().Set("rb", 1);
            Assert.AreEqual(NextStepKind.CloseDayCartBringsGlass, Step(s));
            s.Glass.Cargo = new GlassAmounts().Set("rb", 1);
            Assert.AreEqual(NextStepKind.UnloadCart, Step(s));
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 9);
            Assert.AreEqual(NextStepKind.AcceptGuardedLetter, Step(s));
        }

        [Test]
        public void BuiltGalleryBoard_CarryToCrate()
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            s.ActiveBoard = new GalleryBoard { StainedGlass = "V02", Stage = BoardStage.Built };
            Assert.AreEqual(NextStepKind.CarryGalleryToCrate, Step(s));
        }

        [Test]
        public void EndOfDemo_OnlyExitIsTheEnd()
        {
            var s = NewGameFactory.Create(C);
            foreach (var e in C.OrderSequence) s.Orders[e] = OrderStage.Delivered;
            s.End = true;
            CollectionAssert.AreEqual(new[] { ExitKind.End }, GuidanceRules.Exits(s, C));
        }
    }
}
