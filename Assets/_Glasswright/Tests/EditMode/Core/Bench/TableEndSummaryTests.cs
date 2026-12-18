using Glasswright.Core.Bench.Table;
using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D11 · o painel do fim da mesa (HTML: ds): registra o tempo e escolhe a linha do recorde (primeiro tempo, recorde
    /// novo com o de antes, recorde de pé com o "sem ajuda"), o "sem ajuda" do tempo e o selo.
    /// </summary>
    public sealed class TableEndSummaryTests
    {
        private static TableTimer Timer(double seconds, params string[] aids) => new TableTimer(seconds, aids);

        [Test]
        public void Register_FirstTime_RecordsAndShowsTheFirstTimeLine()
        {
            var s = new GameState();
            var e = TableEndSummary.Register(s, "V04", "classico", 54, Timer(90));
            Assert.AreEqual(RecordLine.FirstTime, e.Line);
            Assert.IsNull(e.LineSeconds);
            Assert.IsTrue(e.NoHelp);
            Assert.AreEqual(90, s.Records["V04|classico|54"].Seconds);
            Assert.AreEqual(54, e.Pieces);
            Assert.IsFalse(e.Sealed);
        }

        [Test]
        public void Register_Faster_ShowsTheNewRecordWithThePreviousTime()
        {
            var s = new GameState();
            TableEndSummary.Register(s, "V04", "classico", 54, Timer(120));
            var e = TableEndSummary.Register(s, "V04", "classico", 54, Timer(100, TableTimer.Border));
            Assert.AreEqual(RecordLine.NewRecord, e.Line);
            Assert.AreEqual(120, e.LineSeconds);
            Assert.IsFalse(e.NoHelp);
            CollectionAssert.AreEqual(new[] { "borda" }, e.Aids);
        }

        [Test]
        public void Register_Slower_ShowsTheStandingRecordAndItsNoHelp()
        {
            var s = new GameState();
            TableEndSummary.Register(s, "V04", "radial", 30, Timer(80));
            var e = TableEndSummary.Register(s, "V04", "radial", 30, Timer(95));
            Assert.AreEqual(RecordLine.Standing, e.Line);
            Assert.AreEqual(80, e.LineSeconds);
            Assert.IsTrue(e.LineNoHelp, "HTML: recorde(t, F.atual.semAjuda)");
            Assert.AreEqual(95, e.Seconds);
        }

        [Test]
        public void Register_SealedWindow_ShowsTheSeal()
        {
            var s = new GameState();
            BenchRecords.Seal(s, "V04", "classico");
            Assert.IsTrue(TableEndSummary.Register(s, "V04", "radial", 30, Timer(5)).Sealed);
        }
    }
}
