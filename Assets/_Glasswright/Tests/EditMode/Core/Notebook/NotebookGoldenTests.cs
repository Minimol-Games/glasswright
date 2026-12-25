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

        private static string ButtonOf(TodayStep step) => step.Place == NotebookPlace.OrderGlassHere
            ? $"Pedir o vidro · {step.Cost} xelins"
            : step.Place == NotebookPlace.None ? null : Buttons[step.Place];

        [TestCaseSource(nameof(Cases))]
        public void Today_MatchesHtml(JObject snapshot, JObject expected)
        {
            var s = HtmlState.FromSnapshot(snapshot);
            var c = HtmlContent.Instance;

            var now = TodayPage.Now(s, c);
            var button = ButtonOf(now);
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

        [TestCaseSource(nameof(Cases))]
        public void Orders_MatchHtml(JObject snapshot, JObject expected)
        {
            var s = HtmlState.FromSnapshot(snapshot);
            var c = HtmlContent.Instance;
            if (snapshot["de"]!["recibos"] is JObject receipts)
                foreach (var r in receipts.Properties()) s.Receipts[r.Name] = r.Value.Value<int>("total");
            var pages = (JObject)expected["pages"]!;
            Assert.AreEqual(pages.Value<string>("selected"), OrdersPage.Default(s, c), "escolhida");
            var orders = ((JObject)pages["orders"]!).Properties().ToList();
            CollectionAssert.AreEqual(orders.Select(o => o.Name).ToList(), OrdersPage.Listed(s, c), "lista");
            foreach (var o in orders)
            {
                var right = o.Value["right"]!.Select(x => x.Value<string>()).ToList();
                var step = OrdersPage.StepOf(s, c, o.Name);
                Assert.AreEqual(o.Value["step"]!.Type != JTokenType.Null, step != null, "passo de " + o.Name);
                if (step is { } at) Assert.AreEqual(o.Value["step"]!.Value<string>("button"), ButtonOf(at), "botão de " + o.Name);

                var delivered = s.Orders[o.Name] == OrderStage.Delivered;
                var note = right.Contains("AGORA") ? OrderNote.Now
                    : right.Contains("PASSO DESTA ENCOMENDA") ? OrderNote.OwnStep
                    : right.Contains("A carta está na correspondência") ? OrderNote.LetterInMail
                    : right.Contains("Espera a encomenda em andamento") ? OrderNote.Waiting
                    : OrderNote.None;
                Assert.AreEqual(note, OrdersPage.Note(s, c, o.Name), "bilhete de " + o.Name);
                Assert.AreEqual(right.Any(l => l.StartsWith("medida: ") && l.EndsWith(" cm")), OrdersPage.SizeKnown(s, o.Name), "medida de " + o.Name);
                var glass = OrdersPage.Glass(s, c, o.Name);
                Assert.AreEqual(right.Contains("LISTA PARA A GLASS CO.") || right.Contains("VIDRO DESTA JANELA"), glass != null, "vidro de " + o.Name);
                Assert.AreEqual(right.Contains("Ir à Glass Co.") && right.Contains("G"), OrdersPage.ShopShortcut(s, c, glass), "atalho de " + o.Name);
                if (!delivered) continue;
                var receipt = right.Contains("O vale está na correspondência, por abrir.") ? ReceiptStatus.InTheMail
                    : right.Contains("O vale chega pelo correio, na manhã seguinte à entrega.") ? ReceiptStatus.OnTheWay
                    : ReceiptStatus.Paid;
                Assert.AreEqual(receipt, OrdersPage.Receipt(s, o.Name), "recibo de " + o.Name);
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void Letters_MatchHtml(JObject snapshot, JObject expected)
        {
            var s = HtmlState.FromSnapshot(snapshot);
            var c = HtmlContent.Instance;
            var de = snapshot["de"]!;
            if (de["recibos"] is JObject receipts)
                foreach (var r in receipts.Properties()) s.Receipts[r.Name] = r.Value.Value<int>("total");
            if (de["cadCar"] is JArray kept)
                foreach (var k in kept) s.KeptLetters.Add(new KeptLetter { LetterId = k.Value<string>("id"), Day = k.Value<int>("d") });
            if (de["bil"] is JArray notes)
                foreach (var n in notes.Select(x => x.Value<string>()).Where(n => !s.Notes.Contains(n))) s.Notes.Add(n);

            var html = expected["letters"]!["kept"]!.Where(k => !k.Value<string>("key").StartsWith("bil:")).ToList();
            LettersPage.Open(s, c);
            var list = LettersPage.Kept(s, c);
            CollectionAssert.AreEqual(html.Select(k => $"{k["key"]} dia {k["day"]} {k["order"]} lida {k.Value<bool>("read")}").ToList(),
                list.Select(l => $"{l.Key} dia {l.Day} {l.OrderId} lida {!LettersPage.IsNew(s, l)}").ToList());
            Assert.AreEqual(html.Count(k => !k.Value<bool>("read")), LettersPage.NewCount(s, c), "novas");
        }

        private static readonly string[] WindowMarks = { "?", "nova", "em obra", "ok" };

        [TestCaseSource(nameof(Cases))]
        public void Craft_MatchesHtml(JObject snapshot, JObject expected)
        {
            var s = HtmlState.FromSnapshot(snapshot);
            var c = HtmlContent.Instance;
            var html = expected["craft"]!;
            CollectionAssert.AreEqual(html["windows"]!.Select(w => w.Value<string>()).ToList(),
                c.OrderSequence.Select(id => WindowMarks[(int)CraftPage.Window(s, id)]).ToList(), "janelas");
            CollectionAssert.AreEqual(html["lessons"]!.Select(l => l[1]!.Value<string>()).ToList(),
                CraftPage.Lessons(s, c, 4).Select(id => HtmlLesson(id)).ToList(), "lições");
            CollectionAssert.AreEqual(html["rosettes"]!.Select(r => r.Value<bool>()).ToList(),
                c.TitleThresholds.Select(t => t <= s.Prestige).ToList(), "rosetas");
        }

        private static string HtmlLesson(string orderId) =>
            HtmlData.Load("pt-BR/orders.json")[orderId]!.Value<string>("ensina");

        [Test]
        public void Golden_CoversEveryCraftWindow() => CollectionAssert.AreEquivalent(WindowMarks,
            Golden.File("notebook")["cases"]!.SelectMany(c => c["craft"]!["windows"]!).Select(w => w.Value<string>()).Distinct().ToList());

        [TestCase(3, 0, 3)]
        [TestCase(8, 0, 8)]
        [TestCase(11, 3, 8)]
        public void LastEntries_KeepsTheNewest(int count, int older, int shown)
        {
            var s = new GameState();
            for (var i = 0; i < count; i++) s.Ledger.Add(new LedgerEntry { Day = i });
            Assert.AreEqual(older, CraftPage.OlderEntries(s, 8));
            var last = CraftPage.LastEntries(s, 8);
            Assert.AreEqual(shown, last.Count);
            Assert.AreEqual(count - 1, last[last.Count - 1].Day);
        }

        [Test]
        public void Golden_CoversEveryLetterKind()
        {
            var keys = ((JArray)Golden.File("notebook")["cases"]!).SelectMany(x => x["letters"]!["kept"]!)
                .Select(k => k.Value<string>("key").Split(':')[0]).ToHashSet();
            CollectionAssert.IsSubsetOf(new[] { "enc", "pag", "agr", "car", "ada" }, keys);
        }

        [Test]
        public void Open_SecondTime_KeepsTheNewMark()
        {
            var s = new GameState { Day = 2 };
            s.KeptLetters.Add(new KeptLetter { LetterId = "hale", Day = 1 });
            LettersPage.Open(s, HtmlContent.Instance);
            Assert.AreEqual(0, LettersPage.NewCount(s, HtmlContent.Instance), "as antigas não contam na primeira vez");
            s.KeptLetters.Add(new KeptLetter { LetterId = "lucy", Day = 2 });
            s.Day = 3;
            LettersPage.Open(s, HtmlContent.Instance);
            Assert.AreEqual(1, LettersPage.NewCount(s, HtmlContent.Instance));
            Assert.IsTrue(LettersPage.MarkSeen(s, LettersPage.Kept(s, HtmlContent.Instance)[0]));
            Assert.IsFalse(LettersPage.MarkSeen(s, LettersPage.Kept(s, HtmlContent.Instance)[0]));
            Assert.AreEqual(0, LettersPage.NewCount(s, HtmlContent.Instance));
        }

        [TestCase(13, 0, 7, 0)]
        [TestCase(13, 6, 7, 3)]
        [TestCase(13, 12, 7, 6)]
        [TestCase(4, 3, 7, 0)]
        public void FirstVisible_CentresTheSelected(int count, int selected, int visible, int first) =>
            Assert.AreEqual(first, LettersPage.FirstVisible(count, selected, visible));

        [Test]
        public void Golden_CoversEveryNoteAndReceipt()
        {
            var pages = ((JArray)Golden.File("notebook")["cases"]!).SelectMany(x => ((JObject)x["pages"]!["orders"]!).Properties())
                .SelectMany(o => o.Value["right"]!).Select(x => x.Value<string>()).ToHashSet();
            CollectionAssert.IsSubsetOf(new[]
            {
                "AGORA", "PASSO DESTA ENCOMENDA", "A carta está na correspondência", "Espera a encomenda em andamento",
                "O vale está na correspondência, por abrir.", "O vale chega pelo correio, na manhã seguinte à entrega.",
            }, pages);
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
