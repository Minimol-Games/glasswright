using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D06 · o medidor da solda (HTML: _gwDur, _gwFaixa e _gwNota), contra o golden bench-solder.json: a duração de
    /// uma volta, a faixa dourada e a nota de cada soltura, com o tempo dos gestos, o tutorial e os erros da junta.
    /// </summary>
    public sealed class SolderMeterTests
    {
        private const double Tolerance = 1e-12;

        private static GestureTime Gestures(string html) => html switch
        {
            "normal" => GestureTime.Normal,
            "folgado" => GestureTime.Relaxed,
            "sem_pressa" => GestureTime.NoRush,
            _ => throw new AssertionException("tempo dos gestos: " + html),
        };

        private static SolderGrade Grade(string html) => html switch
        {
            "pouca" => SolderGrade.Little,
            "boa" => SolderGrade.Good,
            "limpa" => SolderGrade.Clean,
            "escorreu" => SolderGrade.Runny,
            _ => throw new AssertionException("nota: " + html),
        };

        public static IEnumerable<TestCaseData> Cases() =>
            ((JArray)Golden.File("bench-solder")["timing"]!).Select(c => new TestCaseData(
                    (string)c["gestures"], (bool)c["tutorial"]!, (int)c["errors"]!)
                .SetName($"Meter_{c["gestures"]}_Tutorial{c["tutorial"]}_Errors{c["errors"]}_MatchesHtml"));

        [TestCaseSource(nameof(Cases))]
        public void Meter(string gestures, bool tutorial, int errors)
        {
            var c = ((JArray)Golden.File("bench-solder")["timing"]!).First(t =>
                (string)t["gestures"] == gestures && (bool)t["tutorial"]! == tutorial && (int)t["errors"]! == errors);
            var time = Gestures(gestures);

            Assert.AreEqual((double)c["duration"]!, SolderMeter.Duration(time, tutorial), Tolerance, "duração");
            var band = SolderMeter.Band(time, tutorial, errors);
            Assert.AreEqual((double)c["band"]![0]!, band.x, Tolerance, "faixa a");
            Assert.AreEqual((double)c["band"]![1]!, band.y, Tolerance, "faixa b");
            foreach (var g in (JArray)c["grades"]!)
                Assert.AreEqual(Grade((string)g[1]), SolderMeter.Grade(band, (double)g[0]!), "nota em " + g[0]);
        }

        [TestCase(SolderGrade.Clean, true)]
        [TestCase(SolderGrade.Good, true)]
        [TestCase(SolderGrade.Little, false)]
        [TestCase(SolderGrade.Runny, false)]
        public void Holds_OnlyCleanAndGoodSeatTheDrop(SolderGrade grade, bool expected)
        {
            // HTML: _gwSolta, q === "limpa" || q === "boa" → _gwSenta; senão a junta ganha um erro e fica aberta.
            Assert.AreEqual(expected, SolderMeter.Holds(grade));
        }
    }
}
