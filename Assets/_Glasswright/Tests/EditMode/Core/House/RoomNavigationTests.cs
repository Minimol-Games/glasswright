using System;
using Glasswright.Core.House;
using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// C01–C03 · navegação entre os cômodos da casa: entrar marca o cômodo como visitado, Q/E alternam só entre os
    /// visitados (na ordem frente → oficina → pátio, dando a volta) e Esc volta pela porta.
    /// HTML: K0 (L25883), Jo (L25672), j0 marca de.visited (L25997).
    /// </summary>
    public sealed class RoomNavigationTests
    {
        private static RoomNavigation Nav(GameState s, params string[] visited)
        {
            var nav = new RoomNavigation(s);
            foreach (var r in visited) nav.Enter(r);
            return nav;
        }

        [Test]
        public void Enter_Room_MarksVisitedAndCurrent()
        {
            var s = new GameState();
            var nav = new RoomNavigation(s);

            nav.Enter(RoomIds.Workshop);

            Assert.AreEqual(RoomIds.Workshop, nav.Current);
            CollectionAssert.Contains(s.VisitedRooms, RoomIds.Workshop);
        }

        [Test]
        public void Enter_Room_RaisesRoomChanged()
        {
            var nav = new RoomNavigation(new GameState());
            string seen = null;
            nav.RoomChanged += r => seen = r;

            nav.Enter(RoomIds.Shop);

            Assert.AreEqual(RoomIds.Shop, seen);
        }

        [Test]
        public void Enter_UnknownRoom_Throws()
        {
            var nav = new RoomNavigation(new GameState());
            Assert.Throws<ArgumentException>(() => nav.Enter("correio"));
        }

        [Test]
        public void Cycle_NoOtherRoomVisited_ReturnsNull()
        {
            var nav = Nav(new GameState(), RoomIds.Shop);

            Assert.IsNull(nav.Cycle(1));
            Assert.IsNull(nav.Cycle(-1));
        }

        [Test]
        public void Cycle_Forward_SkipsUnvisitedRoom()
        {
            var nav = Nav(new GameState(), RoomIds.Yard, RoomIds.Shop);

            Assert.AreEqual(RoomIds.Yard, nav.Cycle(1));
        }

        [Test]
        public void Cycle_AllVisited_WrapsBothWays()
        {
            var nav = Nav(new GameState(), RoomIds.Workshop, RoomIds.Yard, RoomIds.Shop);

            Assert.AreEqual(RoomIds.Workshop, nav.Cycle(1));
            Assert.AreEqual(RoomIds.Yard, nav.Cycle(-1));
        }

        [Test]
        public void Cycle_DoesNotChangeCurrent()
        {
            var nav = Nav(new GameState(), RoomIds.Workshop, RoomIds.Shop);

            nav.Cycle(1);

            Assert.AreEqual(RoomIds.Shop, nav.Current);
        }

        [Test]
        public void Cycle_VisitedFromSave_Counts()
        {
            var s = new GameState();
            s.VisitedRooms.Add(RoomIds.Workshop);
            var nav = Nav(s, RoomIds.Shop);

            Assert.AreEqual(RoomIds.Workshop, nav.Cycle(1));
        }

        [TestCase(RoomIds.Workshop, RoomIds.Shop)]
        [TestCase(RoomIds.Yard, RoomIds.Workshop)]
        [TestCase(RoomIds.Shop, null)]
        public void BackTarget_Room_IsTheRoomBehindTheDoor(string room, string expected)
        {
            var nav = Nav(new GameState(), room);

            Assert.AreEqual(expected, nav.BackTarget);
        }

        [Test]
        public void BackTarget_BeforeEntering_IsNull()
        {
            Assert.IsNull(new RoomNavigation(new GameState()).BackTarget);
        }

        [Test]
        public void OpenScreen_FromARoom_KeepsTheRoomAndRaisesScreenOpened()
        {
            var nav = Nav(new GameState(), RoomIds.Shop);
            string seen = null;
            nav.ScreenOpened += id => seen = id;

            nav.OpenScreen(ScreenIds.Mail);

            Assert.AreEqual(ScreenIds.Mail, nav.Screen);
            Assert.AreEqual(ScreenIds.Mail, seen);
            Assert.AreEqual(RoomIds.Shop, nav.Current);
        }

        [Test]
        public void BackTarget_OnAScreen_IsTheRoomItWasOpenedFrom()
        {
            // HTML: tv → Ls(n.backTo || n.room || "frente"); a correspondência não tem room e volta à loja.
            var nav = Nav(new GameState(), RoomIds.Shop);
            nav.OpenScreen(ScreenIds.Mail);

            Assert.AreEqual(RoomIds.Shop, nav.BackTarget);
        }

        [Test]
        public void Enter_FromAScreen_ClosesTheScreen()
        {
            var nav = Nav(new GameState(), RoomIds.Shop);
            nav.OpenScreen(ScreenIds.Mail);

            nav.Enter(nav.BackTarget);

            Assert.IsNull(nav.Screen);
            Assert.IsNull(nav.BackTarget);
        }

        [Test]
        public void Cycle_OnAScreen_IsNull()
        {
            // HTML: K0 só troca de cômodo na cena da casa (ie.scene === "A").
            var s = new GameState();
            s.VisitedRooms.Add(RoomIds.Workshop);
            var nav = Nav(s, RoomIds.Shop);
            nav.OpenScreen(ScreenIds.Mail);

            Assert.IsNull(nav.Cycle(1));
        }

        [Test]
        public void OpenScreen_BeforeEntering_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new RoomNavigation(new GameState()).OpenScreen(ScreenIds.Mail));
        }

        [Test]
        public void BackScreen_OnTheVisit_IsTheMap()
        {
            // HTML: ln("visita", { backTo: "mapa" }); o mapa e o correio voltam ao cômodo.
            var nav = Nav(new GameState(), RoomIds.Shop);
            nav.OpenScreen(ScreenIds.Map);
            Assert.IsNull(nav.BackScreen);
            nav.OpenScreen(ScreenIds.Visit);
            Assert.AreEqual(ScreenIds.Map, nav.BackScreen);
            Assert.AreEqual(RoomIds.Shop, nav.Current, "a casa continua no cômodo de onde o mapa abriu");
            nav.OpenScreen(ScreenIds.Install);
            Assert.AreEqual(ScreenIds.Map, nav.BackScreen, "HTML: instal, n.backTo = \"mapa\"");
        }

        [Test]
        public void BackTarget_OnTheWall_IsTheShop_EvenFromTheYard()
        {
            // HTML: tv → Ls(n.backTo || n.room || "frente"), e a parede não tem n.room.
            var nav = Nav(new GameState(), RoomIds.Yard);
            nav.OpenScreen(ScreenIds.Memories);
            Assert.AreEqual(RoomIds.Shop, nav.BackTarget);
        }

        [Test]
        public void BackScreen_OnAMemory_IsTheWall_OnlyThatTime()
        {
            // HTML: n.backTo = n.mem ? "memorias" : "mapa"; a parede volta ao cômodo.
            var nav = Nav(new GameState(), RoomIds.Shop);
            nav.OpenScreen(ScreenIds.Memories);
            Assert.IsNull(nav.BackScreen);
            nav.OpenScreen(ScreenIds.Install, ScreenIds.Memories);
            Assert.AreEqual(ScreenIds.Memories, nav.BackScreen);
            nav.OpenScreen(ScreenIds.Install);
            Assert.AreEqual(ScreenIds.Map, nav.BackScreen);
        }
    }
}
