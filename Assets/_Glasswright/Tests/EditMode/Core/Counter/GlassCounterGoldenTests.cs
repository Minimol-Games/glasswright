using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Glasswright.Core.Counter;
using Glasswright.Core.Glass;
using Glasswright.Core.Notebook;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Counter
{
    /// <summary>
    /// E02 · o balcão da Glass Co. contra o do HTML (Golden/glassco.json, Tools/extract/extract-glassco.mjs): os mesmos
    /// comandos, passo a passo.
    /// </summary>
    public sealed class GlassCounterGoldenTests
    {
        // HTML: Rh, na ordem de GlassSheets.
        private static readonly string[] SheetNames =
        {
            "Rubi catedral", "Âmbar catedral", "Mel martelado", "Verde-garrafa", "Mar raso", "Cobalto", "Violeta opalescente",
            "Rosa antigo", "Leitoso", "Azul martelado", "Âmbar com bolhas", "Esmeralda", "Rubi martelado", "Água-marinha",
        };

        private static readonly Dictionary<string, string> ToolNames = new Dictionary<string, string>
        {
            ["L05"] = "Pano macio", ["L04"] = "Lupa", ["L02"] = "Montes pela forma",
            ["L01"] = "Montes pela cor", ["L03"] = "Localizador",
        };

        private static readonly Dictionary<HaleLine, string> Lines = new Dictionary<HaleLine, string>
        {
            [HaleLine.Welcome1] = "abertura.0", [HaleLine.Welcome2] = "abertura.1", [HaleLine.Welcome3] = "abertura.2",
            [HaleLine.BackToTheList] = "volta.0", [HaleLine.BackOnEvenDay] = "volta.1", [HaleLine.BackOnOddDay] = "volta.2",
            [HaleLine.ToolCloth] = "ver_ferramenta.L05", [HaleLine.ToolMagnifier] = "ver_ferramenta.L04",
            [HaleLine.ToolShapeTrays] = "ver_ferramenta.L02", [HaleLine.ToolColorTrays] = "ver_ferramenta.L01",
            [HaleLine.ToolLocator] = "ver_ferramenta.L03", [HaleLine.ToolOwned] = "ver_ferramenta.ja_tem",
            [HaleLine.ToolInPackage] = "ver_ferramenta.no_pacote", [HaleLine.Glass1] = "ver_vidro.0", [HaleLine.Glass2] = "ver_vidro.1",
            [HaleLine.CrossedOut] = "riscar", [HaleLine.OrderCovered] = "encomenda_coberta", [HaleLine.PaidGlass] = "pagar_so_vidro",
            [HaleLine.PaidTools] = "pagar_so_ferramenta", [HaleLine.PaidBoth] = "pagar_os_dois",
            [HaleLine.ShortTryGallery1] = "sem_dinheiro.0", [HaleLine.ShortTryGallery2] = "sem_dinheiro.1", [HaleLine.Short] = "sem_galeria",
        };

        private static readonly string[] Faces = { "neutra", "sorriso", "preocupada" };
        private static readonly string[] Levels = { "shop", "book", "ask" };

        private static readonly Dictionary<string, CounterKey> Keys = new Dictionary<string, CounterKey>
        {
            ["ArrowLeft"] = CounterKey.Left, ["ArrowRight"] = CounterKey.Right, ["ArrowUp"] = CounterKey.Up, ["ArrowDown"] = CounterKey.Down,
            ["+"] = CounterKey.More, ["-"] = CounterKey.Less, ["Enter"] = CounterKey.Confirm, [" "] = CounterKey.Talk,
            ["Tab"] = CounterKey.SwitchLevel, ["Delete"] = CounterKey.CrossOut, ["p"] = CounterKey.Pay, ["Escape"] = CounterKey.Back,
        };

        private static readonly Dictionary<string, string> FamilyNames = new Dictionary<string, string>
        {
            ["rb"] = "Rubis", ["am"] = "Âmbares", ["vd"] = "Verdes", ["az"] = "Azuis", ["cl"] = "Claros",
        };

        private static IEnumerable<TestCaseData> Visits()
        {
            var trace = (JArray)Golden.File("flow-trace")["trace"]!;
            var n = 0;
            foreach (var c in (JArray)Golden.File("glassco")["cases"]!)
            {
                var call = (JObject)trace[c.Value<int>("index")];
                var snapshot = HtmlState.After((JObject)call["before"]!, (JObject)call["changes"]!);
                foreach (var p in ((JObject)c["set"]!).Properties()) snapshot["de"]![p.Name] = p.Value.DeepClone();
                yield return new TestCaseData(snapshot, c).SetName($"Visit_{n++}_MatchesHtml");
            }
        }

        [TestCaseSource(nameof(Visits))]
        public void Visit_MatchesHtml(JObject snapshot, JObject visit)
        {
            var c = HtmlContent.Instance;
            var s = HtmlState.FromSnapshot(snapshot);
            s.OwnedTools.Clear();
            s.OwnedTools.AddRange(visit["owned"]!.Values<string>());
            Fill(s.Package, snapshot["de"]!["pacote"]);
            Fill(s.PackagesMailed, snapshot["de"]!["pacoteMail"]);
            s.Glass.Seen.Clear();
            if (visit.Value<bool>("returning")) s.Glass.Seen.Add("forn8");

            var steps = visit["steps"]!.ToList();
            var counter = new GlassCounter(s, c, visit.Value<string>("tool"));
            for (var i = 0; i < steps.Count; i++)
            {
                var html = (JObject)steps[i];
                if (i > 0) Do(counter, html.Value<string>("cmd"));
                Compare(counter, s, html, $"passo {i} ({html["cmd"]})");
            }

            CollectionAssert.AreEqual(visit["package"]!.Values<string>().ToList(), s.Package, "pacote");
            CollectionAssert.AreEquivalent(visit["items"]!.Values<string>().ToList(), s.OwnedTools, "ferramentas");
            foreach (var f in GlassSheets.RackFamilies)
                Assert.AreEqual((visit["glass"]!["pedido"] as JObject)?.Value<double?>(f) ?? 0, s.Glass.Ordered?.Get(f) ?? 0, 1e-9, "pedido " + f);
        }

        private static void Do(GlassCounter counter, string command)
        {
            if (Keys.TryGetValue(command, out var key))
            {
                counter.Press(key);
                return;
            }
            var parts = command.Split(':');
            var n = int.Parse(parts[1], CultureInfo.InvariantCulture);
            if (parts[0] == "sh") counter.ChooseSheet(n);
            else if (parts[0] == "dr") counter.ChooseTool(n);
            else if (parts[0] == "sq") counter.SetQuantity(n / 10.0);
            else if (parts[0] == "add") counter.Add();
            else counter.CrossOut(n);
        }

        private static void Compare(GlassCounter counter, GameState s, JObject html, string at)
        {
            Assert.AreEqual(html.Value<int>("coins"), s.Coins, at + ": lata");
            CollectionAssert.AreEqual(html["book"]!.Select(l => Line(HtmlState.OrderBookLine((JObject)l))).ToList(),
                s.OrderBook.Select(Line).ToList(), at + ": livro");
            Assert.AreEqual(html.Value<bool?>("left") ?? false, counter.HasLeft, at + ": saiu");
            if (counter.HasLeft) return;

            Assert.AreEqual(html.Value<bool>("tools"), counter.OnTools, at + ": gaveteiro");
            Assert.AreEqual(html.Value<int>("sel"), counter.RackIndex, at + ": folha");
            Assert.AreEqual(html.Value<int>("tool"), counter.ToolIndex, at + ": ferramenta");
            Assert.AreEqual(html.Value<double>("qty"), counter.SquareMeters, 1e-9, at + ": quantidade");
            Assert.AreEqual(html.Value<string>("level"), Levels[(int)counter.Level], at + ": nível");
            if (counter.Level == CounterLevel.Book) Assert.AreEqual(html.Value<int>("line"), counter.BookLine, at + ": linha");
            if (counter.Level == CounterLevel.Leaving) Assert.AreEqual(html.Value<int>("leave") == 1, counter.LeaveWithoutPaying, at + ": resposta");
            Assert.AreEqual(html.Value<int?>("paid"), counter.Receipt?.Total, at + ": recibo");
            Assert.AreEqual(html.Value<string>("speech"), Text(counter.Speech), at + ": fala");
            Assert.AreEqual(html.Value<string>("face"), Faces[(int)counter.Speech.Face], at + ": expressão");
            Assert.AreEqual(html.Value<int>("more") > 0, counter.HasMoreToSay, at + ": mais falas");
            Assert.AreEqual(html.Value<bool>("gallery"), counter.IsShort && counter.CanPointToGallery, at + ": galeria");
            Assert.AreEqual(html.Value<bool>("bell"), counter.CanPay, at + ": sineta");

            // A colinha: a da encomenda que espera vidro, com o que o livro já cobre.
            var list = ShoppingList.For(s, HtmlContent.Instance, Glasswright.Core.Flow.GuidanceRules.GlassTarget(s));
            if (list == null) return;
            var shown = html["list"]!.Values<string>().ToList();
            foreach (var r in list.Rows)
            {
                var row = shown.IndexOf($"{FamilyNames[r.Family]} {Metres(r.Need)} m²");
                Assert.GreaterOrEqual(row, 0, at + ": colinha sem " + r.Family);
                var status = r.Status == ShoppingStatus.InStock ? "na estante" : r.Status == ShoppingStatus.Paid ? "pago"
                    : r.Status == ShoppingStatus.InTheYard ? "no pátio" : r.Status == ShoppingStatus.InTheBook ? "no pedido"
                    : "levar " + Metres(r.Missing);
                Assert.AreEqual(status, shown[row + 1], at + ": colinha " + r.Family);
            }
        }

        private static string Line(OrderBookLine l) => l.IsGlass ? $"{SheetNames[l.Sheet]} {l.SquareMeters:0.0###}" : l.ToolId;

        private static string Text(HaleSpeech speech) => speech.Line switch
        {
            HaleLine.NotedGlass => $"anotar_vidro|{SheetNames[speech.Sheet]}|{Metres(speech.SquareMeters)}",
            HaleLine.NotedTool => "anotar|" + ToolNames[speech.ToolId],
            _ => Lines[speech.Line],
        };

        private static string Metres(double v) => v.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');

        private static void Fill(List<string> list, JToken from)
        {
            list.Clear();
            if (from is JArray a) list.AddRange(a.Values<string>());
        }
    }
}
