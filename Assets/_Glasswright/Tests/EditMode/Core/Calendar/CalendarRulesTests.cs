using System.Collections.Generic;
using Glasswright.Core.Calendar;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Calendar
{
    /// <summary>B01 · calendário. Compara CalendarRules com NV.dataD (Golden/calendar.json).</summary>
    public sealed class CalendarRulesTests
    {
        private static IEnumerable<GoldenCase> DayCases() => Golden.Cases("calendar", "calendar");

        [TestCaseSource(nameof(DayCases))]
        public void DateOfDay_MatchesHtml(GoldenCase c)
        {
            var date = CalendarRules.DateOfDay(c.Args[0].Value<int>());
            var r = (JObject)c.Result;

            Assert.AreEqual(r["y"]!.Value<int>(), date.Year);
            Assert.AreEqual(r["m"]!.Value<int>(), date.Month);
            Assert.AreEqual(r["d"]!.Value<int>(), date.Day);
            Assert.AreEqual(r["weekday"]!.Value<int>(), (int)date.DayOfWeek);
        }

        [Test]
        public void DateOfDay_ZeroOrNegative_IsFirstDay()
        {
            // HTML: NV.dataD usa (dia || 1) − 1, com mínimo 0
            Assert.AreEqual(CalendarRules.DateOfDay(1), CalendarRules.DateOfDay(0));
            Assert.AreEqual(CalendarRules.DateOfDay(1), CalendarRules.DateOfDay(-3));
        }

        [TestCase(3, true)]   // sexta, 5/4
        [TestCase(2, false)]  // quinta, 4/4
        [TestCase(4, false)]  // segunda, 8/4
        public void IsFriday_MatchesWeekday(int day, bool expected)
        {
            Assert.AreEqual(expected, CalendarRules.IsFriday(day));
        }

        [TestCase(4, true)]   // segunda depois do primeiro fim de semana
        [TestCase(5, false)]
        [TestCase(1, false)]  // o dia 1 é quarta e não vem de fim de semana
        public void FollowsWeekend_OnlyOnMondays(int day, bool expected)
        {
            Assert.AreEqual(expected, CalendarRules.FollowsWeekend(day));
        }

        // HTML: NV.fdsLinha — semanas desde segunda 8/4/1907, módulo o número de frases (NV.FDS tem 3)
        [TestCase(4, 0)]   // 8/4
        [TestCase(9, 1)]   // 15/4
        [TestCase(14, 2)]  // 22/4
        [TestCase(19, 0)]  // 29/4
        [TestCase(5, -1)]  // terça: sem frase
        [TestCase(1, -1)]
        public void WeekendLineIndex_RotatesWeekly(int day, int expected)
        {
            Assert.AreEqual(expected, CalendarRules.WeekendLineIndex(day, 3));
        }
    }
}
