using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C12 · o mapa vivo contra o HTML (Golden/living-map.json, GWmv).</summary>
    public sealed class LivingMapTests
    {
        private static readonly double2[] Pins = new[] { TownMap.Home, "E01", "E02", TownMap.GlassCo, "E05" }.Select(LivingMapPlan.Pin).ToArray();

        private static JObject GoldenFile => Golden.File("living-map");

        private static void AreClose(JToken expected, double2 actual, string what)
        {
            Assert.AreEqual((double)expected[0]!, actual.x, 1e-6, what);
            Assert.AreEqual((double)expected[1]!, actual.y, 1e-6, what);
        }

        [Test]
        public void Track_ThroughTwoCycles_MatchesTheHtml()
        {
            foreach (var e in GoldenFile["track"]!)
            {
                var t = (double)e["t"]!;
                foreach (var (name, actual) in new[] { ("cart", LivingMapPlan.Cart(t)), ("train", LivingMapPlan.Train(t)) })
                {
                    Assert.AreEqual(e[name]!.Type != JTokenType.Null, actual.HasValue, $"{name} {t}");
                    if (actual.HasValue) AreClose(e[name], actual.Value, $"{name} {t}");
                }
                for (var i = 0; i < LivingMapPlan.Gulls; i++)
                {
                    AreClose(e["gulls"]![i], LivingMapPlan.Gull(i, t, out var perched), $"gaivota {i} {t}");
                    Assert.AreEqual((int)e["gulls"]![i]![2]! == 1, perched, $"gaivota {i} {t}");
                }
                for (var i = 0; i < LivingMapPlan.People; i++) AreClose(e["people"]![i], LivingMapPlan.Person(i, t), $"pessoa {i} {t}");
            }
        }

        [Test]
        public void Free_AwayFromPinsAndTags_MatchesTheHtml()
        {
            foreach (var e in GoldenFile["free"]!)
                Assert.AreEqual((int)e[2]! == 1, LivingMapPlan.Free(new double2((double)e[0]!, (double)e[1]!), Pins), e.ToString());
        }

        [Test]
        public void Smoke_OfTheBakeryAndTheWorkshop_MatchesTheHtml()
        {
            var actual = new List<double4>();
            foreach (var (chimney, offset) in new[] { (Pins[1] + new double2(-42, 2), 0.0), (Pins[0] + new double2(-42, -4), 1.3) })
                for (var k = 0; k < LivingMapPlan.Puffs; k++)
                {
                    var puff = LivingMapPlan.Puff(k, chimney, LivingMapPlan.Wind(2), 20, offset);
                    if (LivingMapPlan.Free(puff.xy, Pins)) actual.Add(puff);
                }
            var expected = GoldenFile["smoke"]!;
            Assert.AreEqual(expected.Count(), actual.Count);
            for (var i = 0; i < actual.Count; i++)
                for (var k = 0; k < 4; k++) Assert.AreEqual((double)expected[i]![k]!, actual[i][k], 1e-6, $"baforada {i}");
        }

        [Test]
        public void Windows_LightFromTheBakeryOutwards()
        {
            var windows = new List<double2>();
            LivingMapPlan.Windows(Pins, Pins[1], windows);
            var expected = GoldenFile["windows"]!;
            Assert.AreEqual(LivingMapPlan.LitWindows + 1, expected.Count(), "as doze e a da oficina");
            for (var i = 0; i < windows.Count; i++) AreClose(expected[i], windows[i] - 1.5, $"janela {i}");
        }

        [Test]
        public void Touch_TheSameGull_AnswersFourWays()
        {
            var map = new LivingMap(0);
            map.Tick(10, 0, false);
            foreach (var e in GoldenFile["toys"]!)
            {
                Assert.AreEqual((double)e["at"]!, map.Time, 1e-9);
                Assert.IsTrue(map.Touch(map.Gull(1, out _)));
                Assert.AreEqual((bool)e["feather"]!, map.FeatherFrom.HasValue && map.FeatherAt == map.Time);
                foreach (var p in e["path"]!)
                {
                    var at = map.GullAt(1, map.Time + (double)p[0]!, out _);
                    AreClose(new JArray(p[1], p[2]), at, $"reação {e["k"]} em {p[0]}");
                }
                Assert.IsFalse(map.Touch(map.Gull(1, out _)), "a mesma reação não recomeça antes de 1,5 s");
                map.Tick(8, 0, false);
            }
        }

        [Test]
        public void Touch_AtNight_FindsNoGull_ButTheBellRings()
        {
            var map = new LivingMap(2);
            map.Tick(10, 2, false);
            Assert.IsFalse(map.Touch(map.Gull(1, out _)));
            Assert.IsNull(map.BellAt);
            Assert.IsTrue(map.Touch(LivingMapPlan.Bell + 5));
            Assert.AreEqual(10, map.BellAt);
        }

        [Test]
        public void Tick_WhenTheHourTurns_RingsTheBell_UnlessMotionIsReduced()
        {
            var map = new LivingMap(0);
            Assert.IsFalse(map.Tick(3, 0, false));
            Assert.IsNull(map.BellAt);
            Assert.IsTrue(map.Tick(1, 1, false));
            Assert.AreEqual(4, map.BellAt);
            Assert.AreEqual(4, map.HourChangedAt);

            var still = new LivingMap(0);
            Assert.IsTrue(still.Tick(1, 1, true));
            Assert.IsNull(still.BellAt);
        }

        [Test]
        public void Town_FollowsTheGlassAndTheMail()
        {
            var s = NewGameFactory.Create(HtmlContent.Instance);
            s.Mail.Clear();
            s.Glass = new GlassState { Ordered = new GlassAmounts().Set("az", 0) };
            var town = LivingMapTown.Of(s);
            Assert.IsFalse(town.GlassOrdered || town.CartAtDoor || town.MailComing);

            s.Glass.Ordered = new GlassAmounts().Set("az", .4);
            s.Pending.Add(new PendingPayment());
            town = LivingMapTown.Of(s);
            Assert.IsTrue(town.GlassOrdered);
            Assert.IsTrue(town.MailComing);

            s.Glass.Cargo = new GlassAmounts().Set("rb", .2);
            s.Pending[0].Mailed = true;
            town = LivingMapTown.Of(s);
            Assert.IsTrue(town.CartAtDoor);
            Assert.IsFalse(town.GlassOrdered, "a charrete já chegou");
            Assert.IsFalse(town.MailComing);
        }
    }
}
