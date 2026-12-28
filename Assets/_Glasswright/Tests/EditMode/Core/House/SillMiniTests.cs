using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C01: as miniaturas do peitoril. HTML: ge.sillRefresh.</summary>
    public sealed class SillMiniTests
    {
        private static readonly HtmlContent C = HtmlContent.Instance;

        [Test]
        public void Delivered_NewGame_IsEmpty() => Assert.IsEmpty(SillMini.Delivered(NewGameFactory.Create(C), C));

        [Test]
        public void Delivered_FollowsTheStoryOrder_NotTheDeliveryOrder()
        {
            var s = NewGameFactory.Create(C);
            s.Orders["E05"] = OrderStage.Delivered;
            s.Orders["E01"] = OrderStage.Delivered;
            s.Orders["E02"] = OrderStage.Built;
            CollectionAssert.AreEqual(new[] { "E01", "E05" }, SillMini.Delivered(s, C));
        }

        [Test]
        public void Fit_WideArt_TouchesTheSides()
        {
            var fit = SillMini.Fit(400, 200);
            Assert.AreEqual(128d / 140, fit.x, 1e-9);
            Assert.AreEqual(64d / 180, fit.y, 1e-9);
        }

        [Test]
        public void Fit_TallArt_TouchesTopAndBottom()
        {
            var fit = SillMini.Fit(200, 400);
            Assert.AreEqual(84d / 140, fit.x, 1e-9);
            Assert.AreEqual(168d / 180, fit.y, 1e-9);
        }
    }
}
