using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Achievements;
using Glasswright.Core.Flow;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Achievements
{
    /// <summary>D11 · as conquistas contra o Y0 do HTML (Golden/achievements.json) e o aviso único de cada uma.</summary>
    public sealed class AchievementTests
    {
        // "oficina" fica de fora: o porte não tem decoração (Docs/pos-porte.md).
        private static readonly Dictionary<AchievementId, string> HtmlIds = new Dictionary<AchievementId, string>
        {
            [AchievementId.FirstLight] = "primeira_luz", [AchievementId.BirdsInTheParlour] = "passaros",
            [AchievementId.AlongTheLead] = "pelo_chumbo", [AchievementId.OnlyWhatBroke] = "restauro", [AchievementId.FullChapel] = "capela",
            [AchievementId.FrameFirst] = "estrutura", [AchievementId.InsideOut] = "radial", [AchievementId.GlaziersEyes] = "iris",
            [AchievementId.RoseWindow] = "rosacea", [AchievementId.FourCuts] = "quatro_cortes", [AchievementId.FoundInTheGlass] = "segredo",
            [AchievementId.NothingEscapes] = "todos_segredos", [AchievementId.RecordCollection] = "vitrola",
            [AchievementId.TheTownLightsUp] = "cidade", [AchievementId.AfterTheCredits] = "epilogo",
        };

        private static HtmlContent C => HtmlContent.Instance;

        private static GameState StateOf(JToken html)
        {
            var s = new GameState { Day = 4 };
            foreach (var id in html["delivered"]!.Values<string>()) s.Orders[id] = OrderStage.Delivered;
            foreach (var built in html["built"]!.Values<string>())
            {
                var parts = built.Split('|');
                if (!s.GalleryCuts.TryGetValue(parts[0], out var cuts)) s.GalleryCuts.Add(parts[0], cuts = new HashSet<string>());
                cuts.Add(parts[1]);
            }
            foreach (var v in html["secrets"]!.Values<string>()) s.Secrets[v] = new SecretRecord();
            s.OwnedRecords.Add(RecordsFlow.HouseRecord);
            for (var i = 0; i < html.Value<int>("records"); i++) s.OwnedRecords.Add("disco" + i);
            return s;
        }

        [Test]
        public void IsMet_MatchesHtml()
        {
            var n = 0;
            foreach (var html in Golden.File("achievements")["cases"]!)
            {
                var s = StateOf(html);
                var met = HtmlIds.Where(p => AchievementRules.IsMet(p.Key, s, C)).Select(p => p.Value).ToList();
                CollectionAssert.AreEquivalent(html["met"]!.Values<string>().ToList(), met, $"estado {n++}: {html.ToString(Newtonsoft.Json.Formatting.None)}");
            }
            Assert.Greater(n, 100);
        }

        [Test]
        public void EveryAchievement_HasItsHtmlRule() =>
            CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(AchievementId)), HtmlIds.Keys);

        [Test]
        public void Check_NewlyMet_AnnouncesOnce_AndKeepsTheDay()
        {
            var s = new GameState { Day = 3 };
            var watch = new AchievementWatch(s, C);
            var heard = new List<AchievementId>();
            watch.Unlocked += heard.Add;

            watch.Check();
            CollectionAssert.IsEmpty(heard);

            s.Orders["E01"] = OrderStage.Delivered;
            watch.Check();
            s.Day = 5;
            watch.Check();
            CollectionAssert.AreEqual(new[] { AchievementId.FirstLight }, heard.Where(a => a == AchievementId.FirstLight));
            Assert.AreEqual(3, s.Achievements[AchievementId.FirstLight]);
        }

        [Test]
        public void Open_SaveThatAlreadyMeetsOne_RecordsItSilently()
        {
            var s = new GameState();
            s.Orders["E02"] = OrderStage.Delivered;
            var watch = new AchievementWatch(s, C);
            var heard = 0;
            watch.Unlocked += _ => heard++;
            watch.Check();
            Assert.AreEqual(0, heard);
            Assert.IsTrue(s.Achievements.ContainsKey(AchievementId.BirdsInTheParlour));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void GalleryBoard_BuiltOnTheBench_CountsItsCut_EvenWithoutSale(bool economy)
        {
            var s = new GameState { EconomyEnabled = economy, ActiveBoard = new GalleryBoard { StainedGlass = "V03", Cut = "radial", Pieces = 48 } };
            GalleryFlow.CompleteOnBench(s);
            Assert.IsTrue(AchievementRules.IsMet(AchievementId.InsideOut, s, C));
            CollectionAssert.Contains(GuidanceRules.BuiltDesigns(s, C), "V03");
        }
    }
}
