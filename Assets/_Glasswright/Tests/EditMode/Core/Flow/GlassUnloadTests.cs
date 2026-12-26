using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>C14/B06 · a descarga e a encomenda aceita sem vidro (HTML: NV.vidUnloadDo, NV.vidSemVResolve, NV.descPodeMesa).</summary>
    public sealed class GlassUnloadTests
    {
        private static readonly HtmlContent C = HtmlContent.Instance;

        private static GameState WaitingForGlass()
        {
            var s = NewGameFactory.Create(C);
            GlassFlow.Init(s, C);
            s.GlassMode = GlassMode.On;
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            OrderFlow.Accept(s, C, "E03");
            Assert.AreEqual("E03", s.Glass.AcceptedWithoutGlass);
            s.Measured = true;
            return s;
        }

        [Test]
        public void Unload_ReturnsTheCargo_AndEmptiesTheCart()
        {
            var s = WaitingForGlass();
            Assert.IsNull(GlassFlow.Unload(s));
            s.Glass.Cargo = new GlassAmounts().Set("az", 0.4);
            Assert.AreEqual(0.4, GlassFlow.Unload(s).Get("az"), 1e-9);
            Assert.IsNull(s.Glass.Cargo);
            Assert.AreEqual(0.4, s.Glass.Stock.Get("az"), 1e-9);
        }

        [Test]
        public void Settle_WithTheGlassOnTheRack_SpendsItOnce()
        {
            var s = WaitingForGlass();
            var need = C.GlassNeed("E03");
            foreach (var f in need.Families) s.Glass.Stock.Set(f, need.Get(f) + 0.2);
            GlassFlow.SettleAcceptedWithoutGlass(s, C);
            GlassFlow.SettleAcceptedWithoutGlass(s, C);
            Assert.IsNull(s.Glass.AcceptedWithoutGlass);
            foreach (var f in need.Families) Assert.AreEqual(0.2, s.Glass.Stock.Get(f), 1e-9, f);
            Assert.IsTrue(GlassFlow.CanStartTheOrder(s, C), "o vidro já é dela, mesmo com a estante quase vazia");
        }

        [Test]
        public void Settle_StillShort_KeepsWaiting()
        {
            var s = WaitingForGlass();
            GlassFlow.SettleAcceptedWithoutGlass(s, C);
            Assert.AreEqual("E03", s.Glass.AcceptedWithoutGlass);
            Assert.IsTrue(GlassFlow.TableWaitsForGlass(s, C));
            Assert.IsFalse(GlassFlow.CanStartTheOrder(s, C));
        }

        [Test]
        public void Settle_OrderNoLongerInProduction_ForgetsWithoutSpending()
        {
            var s = WaitingForGlass();
            s.Orders["E03"] = OrderStage.Delivered;
            s.Glass.Stock.Set("az", 5);
            GlassFlow.SettleAcceptedWithoutGlass(s, C);
            Assert.IsNull(s.Glass.AcceptedWithoutGlass);
            Assert.AreEqual(5, s.Glass.Stock.Get("az"), 1e-9);
        }
    }
}
