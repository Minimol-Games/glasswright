using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.Notebook;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Notebook
{
    /// <summary>
    /// E07 · a página Hoje contra o caderno do HTML (Golden/notebook.json, Tools/extract/extract-notebook.mjs) em cada
    /// estado da jogada gravada e nos estados com falta de vidro.
    /// </summary>
    public sealed class NotebookGoldenTests
    {
        private static readonly Dictionary<NotebookPlace, string> Buttons = new Dictionary<NotebookPlace, string>
        {
            [NotebookPlace.GlassCo] = "Ir à Glass Co.", [NotebookPlace.GalleryFolder] = "Abrir a pasta de Bath",
            [NotebookPlace.Calendar] = "Ver o calendário", [NotebookPlace.Mail] = "Ver a correspondência",
            [NotebookPlace.OrderBoard] = "Ver o quadro de encomendas", [NotebookPlace.Map] = "Abrir o mapa",
            [NotebookPlace.Table] = "Ir à mesa da oficina", [NotebookPlace.Crate] = "Ir ao pátio", [NotebookPlace.Cart] = "Ir ao pátio",
        };

        private static readonly Dictionary<LaterKind, string> LaterTitles = new Dictionary<LaterKind, string>
        {
            [LaterKind.ReadMail] = "Ler a correspondência", [LaterKind.BuildGallery] = "Montar o vitral da galeria na mesa",
            [LaterKind.CrateGallery] = "Levar o vitral da galeria ao caixote", [LaterKind.ShipGallery] = "Despachar para Bath",
            [LaterKind.AcceptGuarded] = "Aceitar a carta guardada no quadro", [LaterKind.UnloadCart] = "Descarregar a charrete no pátio",
            [LaterKind.OrderGlassHere] = "Pedir o vidro que falta", [LaterKind.BuyGlass] = "Comprar o vidro que falta",
            [LaterKind.GalleryFolder] = "Fazer um vitral para a galeria de Bath", [LaterKind.TurnPage] = "Virar a folha: a charrete traz o vidro",
        };

        private static readonly string[] ArrivingKinds = { "vidro", "pacote", "disco", "vale" };
        private static readonly string[] Statuses = { "sep", "tem", "patio", "pago", "falta" };

        private static IEnumerable<TestCaseData> Cases()
        {
            var trace = (JArray)Golden.File("flow-trace")["trace"]!;
            var n = 0;
            foreach (var c in (JArray)Golden.File("notebook")["cases"]!)
            {
                var call = (JObject)trace[c.Value<int>("index")];
                var snapshot = HtmlState.After((JObject)call["before"]!, (JObject)call["changes"]!);
                foreach (var p in ((JObject)c["set"]!).Properties()) snapshot["de"]![p.Name] = p.Value.DeepClone();
                yield return new TestCaseData(snapshot, c).SetName($"[{n++}] {c["now"]!.Value<string>("title")}");
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void Today_MatchesHtml(JObject snapshot, JObject expected)
        {
            var s = HtmlState.FromSnapshot(snapshot);
            var c = HtmlContent.Instance;

            var now = TodayPage.Now(s, c);
            var button = now.Place == NotebookPlace.OrderGlassHere ? $"Pedir o vidro · {now.Cost} xelins"
                : now.Place == NotebookPlace.None ? null : Buttons[now.Place];
            Assert.AreEqual(expected["now"]!.Value<string>("order"), now.OrderId, "encomenda");
            Assert.AreEqual(expected["now"]!.Value<string>("button"), button, "botão");
            Assert.AreEqual(expected["now"]!.Value<bool>("free"), now.TurnsThePage, "livre");
            var where = expected["now"]!.Value<string>("where");
            if (now.Place == NotebookPlace.Crate) StringAssert.StartsWith("caixote", where);
            if (now.Place == NotebookPlace.Cart) StringAssert.StartsWith("charrete", where);

            CollectionAssert.AreEqual(expected["later"]!.Select(l => l.Value<string>("title")).ToList(),
                TodayPage.Later(s, c).Select(l => LaterTitles[l]).ToList(), "depois");

            CollectionAssert.AreEqual(expected["arriving"]!.Select(a => a.Value<string>("kind") + a.Value<bool>("arrived")).ToList(),
                TodayPage.Arrivals(s).Select(a => ArrivingKinds[(int)a.Kind] + a.Arrived).ToList(), "a caminho");

            var orders = expected["orders"]!.ToList();
            CollectionAssert.AreEqual(orders.Where(o => o.Value<int>("at") < 8).Select(o => o.Value<string>("id")).ToList(),
                TodayPage.OpenOrders(s, c), "abertas");
            foreach (var o in orders)
            {
                var trail = OrderTrail.Of(s, c, o.Value<string>("id"));
                CollectionAssert.AreEqual(o["steps"]!.Select(x => x.Value<bool>()).ToList(), trail.Done.ToList(), "trilha " + o["id"]);
                Assert.AreEqual(o.Value<int>("at"), trail.Current, "passo " + o["id"]);
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void ShoppingList_MatchesHtml(JObject snapshot, JObject expected)
        {
            var s = HtmlState.FromSnapshot(snapshot);
            var c = HtmlContent.Instance;
            var list = ShoppingList.For(s, c, expected["now"]!.Value<string>("order"));
            if (!(expected["list"] is JObject html))
            {
                Assert.IsNull(list);
                return;
            }
            Assert.IsNotNull(list);
            Assert.AreEqual(html.Value<bool>("sep"), list.SetAside);
            Assert.AreEqual(html.Value<int>("custo"), list.Cost, "custo");
            var rows = html["rows"]!.ToList();
            Assert.AreEqual(rows.Count, list.Rows.Count);
            for (var i = 0; i < rows.Count; i++)
            {
                var r = list.Rows[i];
                Assert.AreEqual(rows[i].Value<string>("k"), r.Family);
                Assert.AreEqual(rows[i].Value<double>("pede"), r.Need, 1e-9, "pede");
                Assert.AreEqual(rows[i].Value<double>("ha"), r.Have, 1e-9, "há");
                Assert.AreEqual(rows[i].Value<double>("resto"), r.Missing, 1e-9, "resto");
                Assert.AreEqual(rows[i].Value<string>("st"), Statuses[(int)r.Status], "pé");
                Assert.AreEqual(rows[i].Value<int>("c"), r.Cost, "preço");
            }
        }

        [Test]
        public void Arrivals_ParcelsAndRecords_ArrivedFirstThenByDay()
        {
            var s = new GameState();
            s.Package.Add("ferro");
            s.PackagesMailed.Add("lupa");
            s.OrderedRecords.Add(new RecordOrder { RecordId = "r2", ArrivalDay = 7 });
            s.OrderedRecords.Add(new RecordOrder { RecordId = "r1", ArrivalDay = 5 });
            s.OrderedRecords.Add(new RecordOrder { RecordId = "r3", ArrivalDay = 5 });
            s.OrderedRecords.Add(new RecordOrder { RecordId = "r4", ArrivalDay = 3, Mailed = true });
            CollectionAssert.AreEqual(new[] { "pacoteTrue0", "pacoteFalse0", "discoTrue0", "discoFalse5", "discoFalse7" },
                TodayPage.Arrivals(s).Select(a => ArrivingKinds[(int)a.Kind] + a.Arrived + a.Day).ToList());
        }

        [Test]
        public void Golden_CoversEveryLaterKindAndBothOrderButtons()
        {
            var cases = (JArray)Golden.File("notebook")["cases"]!;
            var titles = cases.SelectMany(c => c["later"]!).Select(l => l.Value<string>("title")).ToHashSet();
            CollectionAssert.IsSubsetOf(LaterTitles.Values, titles);
            Assert.IsTrue(cases.Any(c => (c["now"]!.Value<string>("button") ?? "").StartsWith("Pedir o vidro")));
        }
    }
}
