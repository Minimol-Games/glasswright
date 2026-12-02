using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>
    /// A12/B11 · próximo passo, saídas e incoerências contra a jogada real (Golden/flow-trace.json, campo "derived"):
    /// depois de cada chamada de topo, o HTML gravou NV.proximoPasso().curto, NV.saida().map(k) e NV.incoerencias().
    /// O teste monta o mesmo estado (antes + mudanças) e compara com GuidanceRules.
    /// </summary>
    public sealed class GuidanceTraceTests
    {
        /// <summary>Texto PT do HTML (curto) → passo do Core. "Amanhã"/"Segunda" é a troca da sexta (NV.fds).</summary>
        private static readonly Dictionary<string, NextStepKind> StepByText = new Dictionary<string, NextStepKind>
        {
            ["medir a janela (porta da rua, mapa)"] = NextStepKind.MeasureWindow,
            ["montar o vitral na mesa (oficina)"] = NextStepKind.BuildOnTable,
            ["levar o painel ao pátio (oficina)"] = NextStepKind.CarryPanelsToYard,
            ["despachar antes o caixote da galeria (pátio)"] = NextStepKind.ShipGalleryCrateFirst,
            ["embalar e despachar o caixote (pátio)"] = NextStepKind.PackAndShip,
            ["embalar e carregar o caixote (pátio)"] = NextStepKind.PackAndLoad,
            ["despachar com o Sr. Tobin (pátio)"] = NextStepKind.DispatchWithTobin,
            ["instalar a janela (mapa)"] = NextStepKind.InstallWindow,
            ["seguir a encomenda no quadro (loja)"] = NextStepKind.FollowOrder,
            ["medir a janela (mapa); o vidro chega amanhã"] = NextStepKind.MeasureGlassArrivesTomorrow,
            ["medir a janela (mapa); o vidro chega segunda"] = NextStepKind.MeasureGlassArrivesTomorrow,
            ["virar a folha: a charrete traz o vidro"] = NextStepKind.TurnPageCartBringsGlass,
            ["medir a janela e comprar o vidro (mapa)"] = NextStepKind.MeasureAndBuyGlass,
            ["abrir a carta na correspondência (mesa da loja)"] = NextStepKind.OpenOrderLetter,
            ["ler a correspondência (mesa da loja)"] = NextStepKind.ReadMail,
            ["aceitar a carta guardada (quadro, loja)"] = NextStepKind.AcceptGuardedLetter,
            ["descarregar a charrete (pátio)"] = NextStepKind.UnloadCart,
            ["fechar o dia: a charrete traz o vidro"] = NextStepKind.CloseDayCartBringsGlass,
            ["comprar o vidro que falta (mapa, Glass Co.)"] = NextStepKind.BuyMissingGlass,
            ["ganhar xelins na pasta da galeria (oficina)"] = NextStepKind.EarnInGallery,
            ["montar o desenho da galeria (mesa)"] = NextStepKind.BuildGalleryBoard,
            ["levar o vitral da galeria ao caixote (pátio)"] = NextStepKind.CarryGalleryToCrate,
            ["despachar o caixote para Bath (charrete)"] = NextStepKind.ShipGalleryToBath,
            ["virar a folha no calendário (loja)"] = NextStepKind.TurnPage,
        };

        private static readonly Dictionary<string, ExitKind> ExitByKey = new Dictionary<string, ExitKind>
        {
            ["fim"] = ExitKind.End, ["cur"] = ExitKind.CurrentOrder, ["correio"] = ExitKind.Mail, ["guardada"] = ExitKind.GuardedLetter,
            ["galeria"] = ExitKind.Gallery, ["descarregar"] = ExitKind.UnloadCart, ["dia"] = ExitKind.CloseDay,
            ["comprar"] = ExitKind.BuyGlass, ["pasta"] = ExitKind.GalleryFolder,
        };

        private static readonly Dictionary<string, IncoherenceKind> IncoherenceByKey = new Dictionary<string, IncoherenceKind>
        {
            ["orfa"] = IncoherenceKind.OrphanLetter, ["guardaViva"] = IncoherenceKind.GuardedButAccepted,
            ["correioVelho"] = IncoherenceKind.StaleMail, ["aceitaOrfa"] = IncoherenceKind.AcceptedOrphan,
            ["curEntregue"] = IncoherenceKind.CurrentDelivered, ["curSemEstado"] = IncoherenceKind.CurrentWithoutStage,
            ["aceitaSemCur"] = IncoherenceKind.AcceptedWithoutCurrent, ["galSemVitral"] = IncoherenceKind.BoardWithoutStainedGlass,
            ["galMesaOcupada"] = IncoherenceKind.BoardOnBusyTable, ["galEstado"] = IncoherenceKind.BoardInvalidStage,
            ["galLibAtras"] = IncoherenceKind.GalleryUnlockLate, ["semBeat"] = IncoherenceKind.MissingBeat,
        };

        private static IEnumerable<TestCaseData> Cases()
        {
            var trace = (JArray)Golden.File("flow-trace")["trace"]!;
            for (var i = 0; i < trace.Count; i++)
            {
                var call = (JObject)trace[i];
                if (call.Value<int?>("depth") != 0 || call["before"] == null || !(call["derived"] is JObject d) || d["error"] != null) continue;
                yield return new TestCaseData(i, call).SetName($"{call.Value<string>("op")}[{i}] → {d.Value<string>("next")}");
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void Guidance_AfterCall_MatchesHtml(int index, JObject call)
        {
            var state = HtmlState.FromSnapshot(HtmlState.After((JObject)call["before"]!, (JObject)call["changes"]!));
            var d = (JObject)call["derived"]!;
            var c = HtmlContent.Instance;

            Assert.IsTrue(StepByText.TryGetValue(d.Value<string>("next")!, out var expectedStep), "texto de passo desconhecido: " + d.Value<string>("next"));
            Assert.AreEqual(expectedStep, GuidanceRules.NextStep(state, c).Kind, "próximo passo");

            var expectedExits = d["exits"]!.Select(t => ExitByKey[t.Value<string>()!]).ToList();
            CollectionAssert.AreEqual(expectedExits, GuidanceRules.Exits(state, c), "saídas");

            var expectedIncoherences = d["incoherences"]!.Select(t =>
            {
                var parts = t.Value<string>()!.Split(':');
                return new Incoherence(IncoherenceByKey[parts[0]], parts.Length > 1 ? parts[1] : null).ToString();
            }).ToList();
            CollectionAssert.AreEqual(expectedIncoherences, GuidanceRules.Incoherences(state, c).Select(x => x.ToString()).ToList(), "incoerências");
        }

        [Test]
        public void Trace_HasGuidanceCases()
        {
            Assert.Greater(Cases().Count(), 30, "o traço precisa do campo derived (Tools/extract/extract-trace.mjs)");
        }
    }
}
