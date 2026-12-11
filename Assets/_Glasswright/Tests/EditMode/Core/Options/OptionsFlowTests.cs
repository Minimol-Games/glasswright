using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Options
{
    /// <summary>
    /// D09 · o jeito de jogar e o nível da mesa contra as regras reais da bancada (HTML: f.aplicarPreset,
    /// f.aplicarMesa, f.setOpcao, f.restaurarPreset, _recalcularPreset, s8, ce, ftq_padroesOpcoes), pelos roteiros de
    /// Tests/Golden/bench-presets.json (Tools/extract/extract-bench-presets.mjs).
    /// </summary>
    public sealed class OptionsFlowTests
    {
        private static JObject GoldenFile => Golden.File("bench-presets");

        private static IEnumerable<string> ScenarioNames() =>
            Golden.File("bench-presets")["scenarios"]!.Select(s => s["name"]!.Value<string>());

        [Test]
        public void Create_NewGame_HasWorkshopNormalDefaults()
        {
            var s = NewGameFactory.Create(HtmlContent.Instance);

            AssertSnapshot(GoldenFile["newGame"]!, s, "jogo novo");
        }

        [TestCaseSource(nameof(ScenarioNames))]
        public void Scenario_EveryStep_MatchesHtml(string name)
        {
            var c = HtmlContent.Instance;
            var scenario = GoldenFile["scenarios"]!.First(x => x["name"]!.Value<string>() == name);
            var s = new GameState();
            OptionsFlow.Init(s, c);
            AssertSnapshot(scenario["start"]!, s, name + " · início");

            var i = 0;
            foreach (var step in scenario["steps"]!)
            {
                switch (step["op"]!.Value<string>())
                {
                    case "preset":
                        var mesa = step["mesa"]!.Type == JTokenType.Null ? null : step["mesa"]!.Value<string>();
                        var table = PresetIds.TryParseTable(mesa, out var level) ? level : (TableLevel?)null;
                        if (PresetIds.TryParsePreset(step["preset"]!.Value<string>(), out var style, out var forced))
                            OptionsFlow.ApplyPreset(s, c, style, forced ?? table);
                        break;
                    case "mesa":
                        if (PresetIds.TryParseTable(step["mesa"]!.Value<string>(), out var only))
                            OptionsFlow.ApplyTable(s, c, only);
                        break;
                    case "opcao":
                        OptionsFlow.SetOption(s, c, step["id"]!.Value<string>(), step["value"]!.Value<string>());
                        break;
                    case "restaurar":
                        OptionsFlow.Restore(s, c);
                        break;
                }
                var where = $"{name} · passo {++i} ({step["op"]})";
                AssertSnapshot(step["after"]!, s, where);
                Assert.AreEqual(step["diferentes"]!.Value<int>(), OptionsFlow.ChangedCount(s, c), where + " · opções mudadas");
            }
        }

        [Test]
        public void TryParsePreset_Master_IsWorkshopOnChallengeTable()
        {
            Assert.IsTrue(PresetIds.TryParsePreset("mestre", out var style, out var forced));
            Assert.AreEqual(PlayStyle.Workshop, style);
            Assert.AreEqual(TableLevel.Challenge, forced);
            Assert.IsFalse(PresetIds.TryParsePreset("nenhum", out _, out _));
        }

        [Test]
        public void IsPurist_PuristStyle_True()
        {
            var c = HtmlContent.Instance;
            var s = NewGameFactory.Create(c);
            Assert.IsFalse(OptionsFlow.IsPurist(s));

            OptionsFlow.ApplyPreset(s, c, PlayStyle.Purist);
            Assert.IsTrue(OptionsFlow.IsPurist(s));
        }

        [Test]
        public void Value_MissingOption_FallsBackToStyleAndTable()
        {
            // Save de antes das opções: o dicionário vem vazio, e o valor sai do jeito e da mesa do jogo.
            var c = HtmlContent.Instance;
            var s = new GameState { PlayStyle = PlayStyle.Cozy, TableLevel = TableLevel.Challenge };

            Assert.AreEqual("ligada", OptionsFlow.Value(s, c, "mesa.lupa"));
            Assert.AreEqual("exato", OptionsFlow.Value(s, c, "mesa.encaixe"));
            Assert.AreEqual("ligados", OptionsFlow.Value(s, c, "mesa.blocos"));
        }

        private static void AssertSnapshot(JToken expected, GameState s, string where)
        {
            var custom = expected["preset"]!.Value<string>() == "personalizado";
            Assert.AreEqual(custom, s.CustomPreset, where + " · personalizado");
            Assert.AreEqual(expected["presetBase"]!.Value<string>(), PresetIds.Id(s.PlayStyle), where + " · jeito");
            Assert.AreEqual(expected["mesa"]!.Value<string>(), PresetIds.Id(s.TableLevel), where + " · mesa");

            var applied = expected["applied"]!.Type == JTokenType.Null ? null : expected["applied"]!.Value<string>();
            var portApplied = s.AppliedPlayStyle == null
                ? null
                : PresetIds.Id(s.AppliedPlayStyle.Value) + "|" + PresetIds.Id(s.AppliedTableLevel!.Value);
            Assert.AreEqual(applied, portApplied, where + " · base aplicada");

            foreach (var p in ((JObject)expected["opcoes"]!).Properties())
            {
                Assert.IsTrue(s.Options.TryGetValue(p.Name, out var value), $"{where} · {p.Name} ausente");
                Assert.AreEqual(p.Value.Value<string>(), value, $"{where} · {p.Name}");
            }
        }
    }
}
