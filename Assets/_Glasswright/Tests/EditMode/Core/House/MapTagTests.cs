using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C12 · a ação da etiqueta em foco e o selo do cliente (HTML: GWmv.acao, GWmv.tick, NV.selo).</summary>
    public sealed class MapTagTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        [Test]
        public void TagAction_FollowsTheOrder()
        {
            var s = NewGameFactory.Create(C);
            Assert.AreEqual(MapTagAction.GoHome, TownMap.TagAction(s, C, TownMap.Home));
            Assert.AreEqual(MapTagAction.Closed, TownMap.TagAction(s, C, TownMap.GlassCo));
            Assert.AreEqual(MapTagAction.NothingToday, TownMap.TagAction(s, C, "E01"));
            s.CurrentOrder = "E01";
            s.CurrentKind = OrderKind.City;
            s.Accepted = true;
            s.Orders["E01"] = OrderStage.Accepted;
            Assert.AreEqual(MapTagAction.MeasureWindow, TownMap.TagAction(s, C, "E01"));
            s.Measured = true;
            Assert.AreEqual(MapTagAction.NothingToday, TownMap.TagAction(s, C, "E01"), "o vitral na oficina: Ch() é falso");
            s.Panels = PanelsLocation.Cart;
            Assert.AreEqual(MapTagAction.InstallWindow, TownMap.TagAction(s, C, "E01"));
            Assert.AreEqual(MapTagAction.NothingToday, TownMap.TagAction(s, C, "E02"));
            s.Orders["E01"] = OrderStage.Delivered;
            Assert.AreEqual(MapTagAction.SeeKeepsake, TownMap.TagAction(s, C, "E01"));
        }

        [Test]
        public void Focus_OnOpen_ShowsNoAction_UntilItMoves()
        {
            var f = new MapTagFocus("E01");
            Assert.IsNull(f.Tick("E01", false, 0));
            Assert.AreEqual("casa", f.Tick("casa", false, 1));
            Assert.AreEqual("casa", f.Tick("casa", false, 3.4));
            Assert.IsNull(f.Tick("casa", false, 3.5), "2,5 s depois de mover");
            Assert.AreEqual("casa", f.Tick("casa", true, 9), "com o ponteiro em cima, fica");
            Assert.IsNull(f.Tick(null, true, 9.1));
        }

        [Test]
        public void SealColour_IsTheMostColourfulPoint()
        {
            var grey = new int4(90, 90, 90, 255);
            Assert.AreEqual(new int3(0xb0, 0x79, 0x3a), WindowSeal.Colour(new[] { grey, new int4(255, 0, 0, 0) }), "sem cor: #b0793a");
            Assert.AreEqual(new int3(200, 40, 40), WindowSeal.Colour(new[]
            {
                grey, new int4(200, 40, 40, 255), new int4(40, 200, 40, 255), new int4(255, 0, 0, 100),
            }), "no empate vale o primeiro; o transparente pesa menos");
        }
    }
}
