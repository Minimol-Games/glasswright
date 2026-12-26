using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// E03 · o registro da estante. Os números dos casos vêm do HTML rodando, com a E05 (rb 0,2 · am 0,3 · az 0,2) aceita
    /// sem vidro (HTML: SCR.est).
    /// </summary>
    public sealed class RackLedgerTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private GameState _s;

        [SetUp]
        public void SetUp()
        {
            _s = NewGameFactory.Create(C);
            _s.Coins = 5;
        }

        private void AcceptE05WithoutGlass()
        {
            foreach (var e in new[] { "E01", "E02", "E03" }) _s.Orders[e] = OrderStage.Delivered;
            _s.Orders["E05"] = OrderStage.Accepted;
            _s.CurrentOrder = "E05";
            foreach (var f in GlassSheets.RackFamilies) _s.Glass.Stock.Set(f, 0);
            _s.Glass.AcceptedWithoutGlass = "E05";
        }

        private RackLedger Open() => new RackLedger(_s, C);

        private static RackLedgerRow Row(RackLedger l, string family) => l.Rows.First(r => r.Family == family);

        [Test]
        public void Open_NewGame_ShowsTheStartingGlassAndNoLetter()
        {
            var l = Open();
            CollectionAssert.AreEqual(new[] { "rb 0", "am 6", "vd 6", "az 7", "cl 7" }, l.Rows.Select(r => r.Family + " " + r.Sheets));
            Assert.AreEqual(RackVerdict.NoLetter, l.Verdict);
            Assert.AreEqual("rb", l.Selected);
            Assert.IsFalse(l.JustArrived, "na primeira vez nada é novo");
            Assert.IsTrue(l.Rows.All(r => r.State == RackNeed.None && r.Used == 0));
        }

        [Test]
        public void EmptyRack_CountsWhatIsMissingAndItsCost()
        {
            AcceptE05WithoutGlass();
            var l = Open();
            Assert.AreEqual("E05", l.OrderId);
            CollectionAssert.AreEqual(new[] { 0.2, 0.3, 0, 0.2, 0 }, l.Rows.Select(r => r.Missing));
            Assert.AreEqual(0.7, l.MissingTotal);
            Assert.AreEqual(53, l.MissingCost, "20 + 21 + 12");
            Assert.AreEqual(RackVerdict.Missing, l.Verdict);
            Assert.IsTrue(l.ShortOfCoins, "5 xelins na lata");
        }

        [Test]
        public void ShortOfCoins_NotWithEnoughInTheTin_NorWithAnOrderOnItsWay()
        {
            AcceptE05WithoutGlass();
            _s.Coins = 53;
            Assert.IsFalse(Open().ShortOfCoins);
            _s.Coins = 5;
            _s.Glass.Ordered = new GlassAmounts().Set("rb", 0.2);
            var l = Open();
            Assert.AreEqual(RackVerdict.Missing, l.Verdict);
            Assert.IsFalse(l.ShortOfCoins, "HTML: !v.pedido && !v.carga");
        }

        [Test]
        public void Ordered_CountsWhatComes_AndSaysWhatArrivedSinceTheLastTime()
        {
            AcceptE05WithoutGlass();
            Open();
            _s.Glass.Ordered = new GlassAmounts().Set("rb", 0.2).Set("am", 0.4);
            _s.Glass.Stock.Set("az", 0.2);
            _s.Glass.Stock.Set("vd", 4.3);
            var l = Open();
            CollectionAssert.AreEqual(
                new[] { RackNeed.WithTheCart, RackNeed.WithTheCart, RackNeed.None, RackNeed.OnTheRack, RackNeed.None },
                l.Rows.Select(r => r.State));
            Assert.AreEqual(4, Row(l, "am").ComingSheets);
            Assert.IsTrue(Row(l, "am").Ordered);
            Assert.IsFalse(Row(l, "am").InTheYard);
            Assert.AreEqual(43, Row(l, "vd").NewSheets);
            Assert.AreEqual(2, Row(l, "az").NewSheets);
            Assert.IsTrue(l.JustArrived);
            Assert.AreEqual(RackVerdict.OnTheWay, l.Verdict);
            Assert.AreEqual("rb", l.Selected, "o rubi ainda falta na estante (NV.vidFalta)");
        }

        [Test]
        public void Cargo_IsInTheYard_AndTheLedgerRemembersWhatWasUsed()
        {
            AcceptE05WithoutGlass();
            _s.Glass.Stock.Set("vd", 4.3);
            Open();
            _s.Glass.Cargo = new GlassAmounts().Set("rb", 0.2).Set("am", 0.4);
            _s.Glass.Stock.Set("vd", 4.0);
            var l = Open();
            Assert.IsTrue(Row(l, "rb").InTheYard);
            Assert.AreEqual(0.3, Row(l, "vd").Used);
            Assert.AreEqual(0, Row(l, "vd").NewSheets);
            Assert.AreEqual(0, Row(Open(), "vd").Used, "só na primeira vez que se abre depois do uso");
        }

        [Test]
        public void EnoughGlass_SaysSo_AndStartsOnWhatArrived()
        {
            AcceptE05WithoutGlass();
            Open();
            foreach (var f in new[] { "am", "az" }) _s.Glass.Stock.Set(f, 0.5);
            _s.Glass.Stock.Set("rb", 0.2);
            var l = Open();
            Assert.AreEqual(RackVerdict.Enough, l.Verdict);
            Assert.AreEqual("rb", l.Selected);

            _s.Glass.Stock.Set("vd", 0.4);
            Assert.AreEqual("vd", Open().Selected);
        }

        [Test]
        public void RelaxedGlass_AsksForNothing()
        {
            AcceptE05WithoutGlass();
            _s.GlassMode = GlassMode.Relax;
            var l = Open();
            Assert.IsNull(l.OrderId);
            Assert.AreEqual(RackVerdict.GlassComesWithTheLetter, l.Verdict);
            Assert.AreEqual(0, l.MissingTotal);
            _s.GlassMode = GlassMode.Off;
            Assert.AreEqual(RackVerdict.NoLetter, Open().Verdict);
        }

        [Test]
        public void Move_StopsAtBothEnds()
        {
            var l = Open();
            l.Move(-1);
            Assert.AreEqual("rb", l.Selected);
            for (var i = 0; i < 9; i++) l.Move(1);
            Assert.AreEqual("cl", l.Selected);
            l.Select("vd");
            Assert.AreEqual("vd", l.Selected);
            l.Select("xx");
            Assert.AreEqual("vd", l.Selected);
        }
    }
}
