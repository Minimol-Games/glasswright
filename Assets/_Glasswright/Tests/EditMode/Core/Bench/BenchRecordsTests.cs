using System.Linq;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D11 · os recordes de tempo e o selo de latão (HTML: registrarTempo, selar, mesaDesafio, economia): o recorde
    /// novo, o melhor sem ajuda sobre um recorde com ajuda, o selo uma vez por vitral e a mesa Desafio de verdade.
    /// </summary>
    public sealed class BenchRecordsTests
    {
        [Test]
        public void Key_IsGlassCutAndPieces()
        {
            Assert.AreEqual("V04|classico|54", BenchRecords.Key("V04", "classico", 54));
        }

        [Test]
        public void RegisterTime_First_IsNewWithoutPrevious_AndRoundsLikeJs()
        {
            var s = new GameState { Day = 3 };
            var r = BenchRecords.RegisterTime(s, "k", 90.5, false);
            Assert.IsTrue(r.IsNew);
            Assert.IsNull(r.Previous);
            Assert.AreEqual(91, r.Current.Seconds, "HTML: Math.round sobe no ,5");
            Assert.IsFalse(r.Current.NoHelp);
            Assert.AreEqual(3, r.Current.Day);
            Assert.AreSame(r.Current, s.Records["k"]);
        }

        [Test]
        public void RegisterTime_Faster_ReplacesTheRecord_AndKeepsThePrevious()
        {
            var s = new GameState();
            BenchRecords.RegisterTime(s, "k", 120, false);
            var r = BenchRecords.RegisterTime(s, "k", 100.2, true);
            Assert.IsTrue(r.IsNew);
            Assert.AreEqual(120, r.Previous.Seconds);
            Assert.AreEqual(100, r.Current.Seconds);
            Assert.IsTrue(r.Current.NoHelp);
        }

        [Test]
        public void RegisterTime_SlowerWithoutHelp_OverAHelpedRecord_KeepsTheBestNoHelpTime()
        {
            var s = new GameState();
            BenchRecords.RegisterTime(s, "k", 100, false);
            var r = BenchRecords.RegisterTime(s, "k", 150, true);
            Assert.IsFalse(r.IsNew);
            Assert.AreEqual(100, r.Current.Seconds);
            Assert.AreEqual(150, r.Current.NoHelpSeconds);
            BenchRecords.RegisterTime(s, "k", 160, true);
            Assert.AreEqual(150, s.Records["k"].NoHelpSeconds, "HTML: só se ≤ tSemAjuda");
            BenchRecords.RegisterTime(s, "k", 140, true);
            Assert.AreEqual(140, s.Records["k"].NoHelpSeconds);
        }

        [Test]
        public void RegisterTime_SlowerWithHelp_OrOverANoHelpRecord_ChangesNothing()
        {
            var s = new GameState();
            BenchRecords.RegisterTime(s, "a", 100, false);
            BenchRecords.RegisterTime(s, "a", 150, false);
            Assert.IsNull(s.Records["a"].NoHelpSeconds);
            BenchRecords.RegisterTime(s, "b", 100, true);
            BenchRecords.RegisterTime(s, "b", 150, true);
            Assert.IsNull(s.Records["b"].NoHelpSeconds);
            Assert.AreEqual(100, s.Records["b"].Seconds);
        }

        [Test]
        public void Seal_OncePerWindow()
        {
            var s = new GameState { Day = 5 };
            Assert.IsTrue(BenchRecords.Seal(s, "V04", "radial"));
            Assert.IsFalse(BenchRecords.Seal(s, "V04", "classico"));
            Assert.AreEqual("radial", s.Seals["V04"].Cut);
            Assert.AreEqual(5, s.Seals["V04"].Day);
        }

        [Test]
        public void IsChallengeTable_ChallengeLevelWithItsValues_OnlyUntilAnOptionChanges()
        {
            var c = HtmlContent.Instance;
            var s = new GameState();
            OptionsFlow.Init(s, c);
            Assert.IsFalse(BenchRecords.IsChallengeTable(s, c));
            OptionsFlow.ApplyPreset(s, c, PlayStyle.Workshop, TableLevel.Challenge);
            Assert.IsTrue(BenchRecords.IsChallengeTable(s, c));
            var o = c.Options.First(x => x.Scope == OptionScope.Table && x.TableValues.Values.Distinct().Count() > 1);
            var other = o.TableValues.Values.First(v => v != o.TableValues[TableLevel.Challenge]);
            OptionsFlow.SetOption(s, c, o.Id, other);
            Assert.IsFalse(BenchRecords.IsChallengeTable(s, c), "HTML: n4.every(... === M0[a].desafio)");
        }

        [Test]
        public void CountsRecords_OnlyThePurist()
        {
            Assert.IsTrue(BenchRecords.CountsRecords(new GameState { PlayStyle = PlayStyle.Purist }));
            Assert.IsFalse(BenchRecords.CountsRecords(new GameState { PlayStyle = PlayStyle.Workshop }));
        }
    }
}
