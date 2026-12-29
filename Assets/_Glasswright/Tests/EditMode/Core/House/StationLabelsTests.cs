using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>A06, A08 · a etiqueta em cima da estação em foco (HTML: #label do hub, st.dyn, GW.benchLabel).</summary>
    public sealed class StationLabelsTests
    {
        [Test]
        public void For_CoveredStation_PullsTheSheet()
        {
            var s = new GameState();
            s.Sheets["mesa"] = 1;
            Assert.AreEqual(StationLabel.PullSheet, StationLabels.For(s, RoomIds.Workshop, "mesa"));
        }

        [Test]
        public void For_Mail_WithoutLetters_HasNoKey()
        {
            var s = new GameState { MailDone = false };
            Assert.AreEqual(StationLabel.Name, StationLabels.For(s, RoomIds.Shop, "cor"));
            s.MailDone = true;
            var label = StationLabels.For(s, RoomIds.Shop, "cor");
            Assert.AreEqual(StationLabel.NoNewMail, label);
            Assert.IsFalse(StationLabels.ShowsTheKey(label));
            Assert.IsTrue(StationLabels.ShowsTheKey(StationLabel.Name));
        }

        [Test]
        public void For_TinAndCart_FollowTheMoneyAndTheGlass()
        {
            var s = new GameState();
            Assert.AreEqual(StationLabel.TinCoins, StationLabels.For(s, RoomIds.Shop, "lata"));
            Assert.AreEqual(StationLabel.Name, StationLabels.For(s, RoomIds.Yard, "carroca"));
            s.Glass = new GlassState { Cargo = new GlassAmounts().Set("az", 0.2) };
            Assert.AreEqual(StationLabel.CartToUnload, StationLabels.For(s, RoomIds.Yard, "carroca"));
        }

        [Test]
        public void For_Table_FollowsTheBench()
        {
            var s = new GameState();
            StationLabel Label() => StationLabels.For(s, RoomIds.Workshop, "mesa");
            Assert.AreEqual(StationLabel.Name, Label(), "sem encomenda");
            s.CurrentOrder = "E01";
            s.Accepted = true;
            Assert.AreEqual(StationLabel.TableBuild, Label());

            var table = new BenchTableSave();
            for (var i = 0; i < 4; i++) table.Pieces.Add(new SavedPiece());
            s.BenchOrders["E01"] = new BenchOrderRecord { Table = table };
            Assert.AreEqual(StationLabel.TableBuild, Label(), "nenhuma peça no lugar");
            table.Pieces[2].Placed = true;
            Assert.AreEqual(StationLabel.TableResume, Label());
            Assert.AreEqual((1, 4), StationLabels.BenchCount(s));
            foreach (var p in table.Pieces) p.Placed = true;
            Assert.AreEqual(StationLabel.TableBuild, Label(), "HTML: done < n");

            s.Panels = PanelsLocation.Table;
            Assert.AreEqual(StationLabel.TablePanelsReady, Label());
            s.Panels = PanelsLocation.Yard;
            Assert.AreEqual(StationLabel.Name, Label());
        }

        [TestCase(RoomIds.Shop, "ofi", true)]
        [TestCase(RoomIds.Workshop, "patio", true)]
        [TestCase(RoomIds.Yard, "oficina", true)]
        [TestCase(RoomIds.Shop, "porta", false)]
        [TestCase(RoomIds.Yard, "portao", false)]
        public void IsDoor_OnlyBetweenRooms(string room, string station, bool door) =>
            Assert.AreEqual(door, StationLabels.IsDoor(room, station), "HTML: kind room");
    }
}
