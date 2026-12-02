using Glasswright.Core.Flow;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>
    /// Checkpoint da Fase 1 · a demo inteira jogada só pelas regras do Core, seguindo o próximo passo como o roteiro
    /// automático da v10.3 (tests/v10/auto3.js): mesmo atalho de vidro (vidCheat: 9 m² por família antes de cada aceite)
    /// e o mesmo ciclo da galeria (V02, clássico, 108, no 1º dia livre). Fim esperado: dia 10, seis entregas, 595 xelins.
    /// </summary>
    public sealed class CampaignSimulationTests
    {
        [Test]
        public void ScriptedPlayer_DaysOneToTen_EndsWith595Shillings()
        {
            var log = new System.Text.StringBuilder();
            var s = ScriptedPlayer.PlayDemo(HtmlContent.Instance, log);

            Assert.AreEqual(10, s.Day, log.ToString());
            foreach (var e in HtmlContent.Instance.OrderSequence) Assert.AreEqual(OrderStage.Delivered, s.Orders[e], e);
            Assert.AreEqual(595, s.Coins, log.ToString());
            Assert.AreEqual(0, GuidanceRules.Incoherences(s, HtmlContent.Instance).Count, "fim sem incoerências");
        }

        [Test]
        public void ScriptedPlayer_DispatchDays_MatchTheRealPlaythrough()
        {
            // Dias de despacho da jogada real (Golden/flow-trace.json, de.desp ao fim): E01 1, E02 2, E03 4, E05 5, E06 7, E09 9.
            var trace = (JArray)Golden.File("flow-trace")["trace"]!;
            JObject last = null;
            foreach (var call in trace) if (call["before"] != null) last = (JObject)call;
            var expected = (JObject)last!["before"]!["de"]!["desp"]!;

            var s = ScriptedPlayer.PlayDemo(HtmlContent.Instance, new System.Text.StringBuilder());

            foreach (var p in expected.Properties())
                Assert.AreEqual(p.Value.Value<int>(), s.DispatchDay[p.Name], p.Name);
        }
    }
}
