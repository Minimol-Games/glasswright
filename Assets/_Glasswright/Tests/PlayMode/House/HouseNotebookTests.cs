using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.Economy;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.UI.Paper;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// E07 · o caderno da oficina: a estação e a tecla Y abrem a página Hoje; o passo, a lista de vidro e a folha da
    /// direita dizem o mesmo que o HTML (Golden/notebook.json, índice 121); Enter leva ao lugar do passo; o vidro pode
    /// ser pedido dali; Esc fecha e deixa o foco no caderno. A aba Encomendas lista as que chegaram e abre a folha de
    /// cada uma, com a trilha, o passo, a lista de vidro e o recibo. A aba Cartas lidas guarda as cartas, com a marca
    /// das novas.
    /// </summary>
    public sealed class HouseNotebookTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            Assert.IsNotNull(_boot, "cena da casa sem o bootstrap");
            yield return null;
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        // A capela da Irene aceita sem vidro, com a estante vazia (golden, índice 121).
        private void MissingGlass(int coins)
        {
            var s = _boot.State;
            s.Day = 5;
            s.Coins = coins;
            s.Mail.Clear();
            s.Pending.Clear();
            foreach (var id in new[] { "E01", "E02", "E03" }) s.Orders[id] = OrderStage.Delivered;
            s.Orders["E05"] = OrderStage.Accepted;
            s.CurrentOrder = "E05";
            s.Accepted = true;
            s.Measured = false;
            s.Built = false;
            s.Panels = PanelsLocation.None;
            s.GalleryUnlocked = true;
            s.Glass ??= new GlassState();
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            s.Glass.Ordered = null;
            s.Glass.Cargo = null;
            s.Glass.Guarded.Clear();
            s.Glass.AcceptedWithoutGlass = "E05";
        }

        private NotebookView Notebook => _boot.Notebook;

        [UnityTest]
        public IEnumerator KeyY_OpensToday_WithTheTextsOfTheHtml()
        {
            yield return LoadScene();
            MissingGlass(0);
            yield return Tap(_keyboard.yKey);
            Assert.IsTrue(Notebook.Shown, "HTML: Y na loja abre o caderno");

            Assert.AreEqual("Caderno da oficina", Notebook.TextOf("cad-titulo"));
            Assert.AreEqual("TERÇA-FEIRA, 9 DE ABRIL DE 1907", Notebook.TextOf("cad-data"));
            Assert.AreEqual("A CAPELA DE MERROWBY · IRENE PASCOE", Notebook.TextOf("cad-encomenda"));
            Assert.AreEqual("Ganhar xelins na pasta da galeria", Notebook.TextOf("cad-passo"));
            Assert.AreEqual("Onde: pasta da galeria, na oficina", Notebook.TextOf("cad-onde"));
            Assert.AreEqual("Abrir a pasta de Bath", Notebook.TextOf("cad-ir-texto"));
            Assert.IsNull(Notebook.TextOf("cad-detalhe"), "com botão, sem o texto longo");

            var page = Notebook.Today;
            Assert.AreEqual("Lista para a Glass Co.", page.GlassHeading);
            CollectionAssert.AreEqual(new[]
            {
                "Rubis|0,2 m²|<b>levar 0,2 m²</b> · 20 xelins",
                "Âmbares|0,3 m²|<b>levar 0,3 m²</b> · 21 xelins",
                "Azuis|0,2 m²|<b>levar 0,2 m²</b> · 12 xelins",
            }, page.Glass.Select(r => r.Name + "|" + r.Amount + "|" + r.Status).ToArray());
            Assert.AreEqual("Falta levar: 53 xelins de vidro. Na lata: 0 xelins. A galeria de Bath compra o que você produzir.",
                page.GlassNote);
            Assert.AreEqual("SEM NADA PARA FAZER?", Notebook.TextOf("cad-pe-cab"));

            Assert.AreEqual("Nenhuma compra a caminho.", Notebook.TextOf("cad-caminho-vazio"));
            Assert.AreEqual(1, page.Orders.Count);
            Assert.AreEqual("A capela de Merrowby", page.Orders[0].Title);
            Assert.AreEqual("Irene Pascoe · passo 2 de 8 · Medida", page.Orders[0].Line);
            Assert.AreEqual("95 xelins", page.Orders[0].Right);
            Assert.AreEqual("0 xelins", Notebook.TextOf("cad-saldo"));
            Assert.AreEqual("· Irene paga 95 xelins na entrega.", Notebook.TextOf("cad-saldo-texto").Trim());
            Assert.AreEqual("Q E aba \u2191\u2193 escolher Enter fazer o passo de agora Esc fechar", Notebook.HintText);
            Assert.AreEqual("1 aberta", Notebook.TextOf("cad-aba-enc-sub"));
        }

        // Golden/notebook.json, índice 121: as páginas da aba Encomendas.
        [UnityTest]
        public IEnumerator OrdersTab_ShowsTheListAndTheSheetOfEachOrder()
        {
            yield return LoadScene();
            MissingGlass(0);
            var s = _boot.State;
            s.Receipts["E02"] = 80;
            s.ReceiptParts["E02"] = new OrderPayment(80, 12, 43, 15, 10, 48);
            s.DispatchDay["E02"] = 3;
            _boot.OpenNotebook();
            yield return null;
            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(NotebookTab.Orders, Notebook.Tab, "HTML: E passa à aba seguinte");
            var page = Notebook.Orders;
            Assert.AreEqual("3 DE 6 ENTREGUES", Notebook.TextOf("cad-enc-conta"));
            CollectionAssert.AreEqual(new[]
            {
                "A janela da cozinha|Lucy Bunting · Padaria da Lucy|Entregue",
                "Pássaros na sala|Família Ellery · Casa dos Ellery|Entregue",
                "A coruja de Brackenford|Agatha Penrose · por carta · Brackenford|Entregue",
                "A capela de Merrowby|Irene Pascoe · Capela de Merrowby|Medida",
            }, page.Rows.Select(r => r.Title + "|" + r.Line + "|" + r.Right).ToArray());
            Assert.AreEqual("As outras 2 chegam pelo correio nos próximos dias.", Notebook.TextOf("cad-enc-nota"));
            Assert.AreEqual("NO JOGO COMPLETO, MAIS 6 ENCOMENDAS", Notebook.TextOf("cad-enc-completo"));

            Assert.AreEqual("E05", page.Selected, "abre na encomenda do passo de agora");
            Assert.AreEqual("medida: a tirar na visita", Notebook.TextOf("cad-enc-medida"));
            Assert.AreEqual("Paga <b>95 xelins</b> na entrega.", Notebook.TextOf("cad-enc-paga"));
            CollectionAssert.AreEqual(new[] { "Carta", "Medida", "Vidro", "Montagem", "Solda", "Caixote", "Charrete", "Entrega" },
                page.Sheet.Steps.Select(x => x.Name).ToArray());
            Assert.AreEqual("AGORA", Notebook.TextOf("cad-enc-agora-cab"));
            Assert.AreEqual("Ganhar xelins na pasta da galeria", Notebook.TextOf("cad-enc-passo"));
            Assert.AreEqual("Abrir a pasta de Bath", Notebook.TextOf("cad-enc-ir-texto"));
            Assert.AreEqual("LISTA PARA A GLASS CO.", Notebook.TextOf("cad-enc-vidro-cab"));
            Assert.AreEqual("Ir à Glass Co.", Notebook.TextOf("cad-enc-loja-texto"));
            Assert.AreEqual("Q E aba \u2191\u2193 encomenda Enter fazer o passo Esc fechar", Notebook.HintText);

            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual("E05", Notebook.Orders.Selected, "a lista não dá a volta");
            yield return Tap(_keyboard.upArrowKey);
            Assert.AreEqual("E03", Notebook.Orders.Selected);
            Assert.AreEqual("medida: 78 × 99 cm", Notebook.TextOf("cad-enc-medida"));
            Assert.AreEqual("Planta", Notebook.Orders.Sheet.Steps[1].Name);
            Assert.AreEqual("Despacho", Notebook.Orders.Sheet.Steps[7].Name);
            Assert.AreEqual("Combinado: <b>50 xelins</b>.", Notebook.TextOf("cad-enc-paga"));
            Assert.AreEqual("O vale chega pelo correio, na manhã seguinte à entrega.", Notebook.TextOf("cad-enc-recibo-nota"));
            Assert.IsNotNull(Notebook.Orders.Sheet.Picture, "a miniatura do vitral entregue");
            Assert.AreEqual("Q E aba \u2191\u2193 encomenda Esc fechar", Notebook.HintText);

            yield return Tap(_keyboard.upArrowKey);
            Assert.AreEqual("Pagou <b>80 xelins</b>.", Notebook.TextOf("cad-enc-paga"));
            Assert.AreEqual("ENTREGUE · 5 DE ABRIL", Notebook.TextOf("cad-enc-entregue"));
            Assert.AreEqual("Recebido de Família Ellery", Notebook.TextOf("cad-enc-recibo-de"));
            Assert.AreEqual("carta 12, peças 43, limpeza 15, nível 10", Notebook.TextOf("cad-enc-recibo-nota"));

            yield return Tap(_keyboard.digit1Key);
            Assert.AreEqual(NotebookTab.Today, Notebook.Tab);
            yield return Tap(_keyboard.qKey);
            Assert.AreEqual(NotebookTab.Craft, Notebook.Tab, "HTML: Q dá a volta para a última aba");
            yield return Tap(_keyboard.qKey);
            Assert.AreEqual(NotebookTab.Letters, Notebook.Tab);
            yield return Tap(_keyboard.qKey);
            Assert.AreEqual(NotebookTab.Orders, Notebook.Tab);
            Assert.AreEqual("E02", Notebook.Orders.Selected, "a escolhida continua escolhida");
        }

        [UnityTest]
        public IEnumerator OrdersTab_OpensFromToday_AndGGoesToTheGlassCo()
        {
            yield return LoadScene();
            MissingGlass(0);
            _boot.OpenNotebook();
            yield return null;
            yield return Tap(_keyboard.upArrowKey);
            Assert.AreEqual(Notebook.Today.Later.Count, Notebook.Focused, "HTML: a encomenda aberta fecha a roda do foco");
            StringAssert.Contains("Enter abrir", Notebook.HintText);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(NotebookTab.Orders, Notebook.Tab);
            Assert.AreEqual("E05", Notebook.Orders.Selected);
            yield return Tap(_keyboard.gKey);
            Assert.IsFalse(Notebook.Shown);
            Assert.AreEqual(ScreenIds.Map, _boot.Navigation.Screen, "HTML: irMapa(\"forn\")");
        }

        [UnityTest]
        public IEnumerator OrdersTab_WithoutOrders_SaysWhereTheyComeFrom()
        {
            yield return LoadScene();
            var s = _boot.State;
            foreach (var id in s.Orders.Ids.ToArray()) Assert.Fail("jogo novo já com a encomenda " + id);
            _boot.OpenNotebook();
            Notebook.OpenTab(NotebookTab.Orders);
            Assert.AreEqual("nenhuma aberta", Notebook.TextOf("cad-aba-enc-sub"));
            Assert.IsNull(Notebook.Orders.Selected);
            StringAssert.StartsWith("Nenhuma encomenda ainda.", Notebook.TextOf("cad-enc-nota"));
            StringAssert.StartsWith("As encomendas aparecem aqui", Notebook.TextOf("cad-enc-vazio"));
            Notebook.MoveFocus(1);
            Assert.IsNull(Notebook.Orders.Selected);
        }

        // As cartas do dia 5 da jogada gravada (Golden/notebook.json), menos os bilhetes da Ada pela casa.
        private void KeptLetters()
        {
            MissingGlass(0);
            var s = _boot.State;
            s.Notes.Add("carta");
            s.DispatchDay["E01"] = 1;
            s.DispatchDay["E02"] = 2;
            s.DispatchDay["E03"] = 4;
            s.Receipts["E01"] = 30;
            s.Receipts["E02"] = 80;
            s.Receipts["E03"] = 60;
            s.ReceiptParts["E03"] = new OrderPayment(60, 12, 38, 0, 10, 48);
            s.KeptLetters.Add(new KeptLetter { LetterId = "hale", Day = 2 });
            s.KeptLetters.Add(new KeptLetter { LetterId = "pembroke", Day = 3 });
            s.KeptLetters.Add(new KeptLetter { LetterId = "lucy", Day = 3 });
        }

        [UnityTest]
        public IEnumerator LettersTab_ListsTheKeptLetters_AndClearsTheNewMark()
        {
            yield return LoadScene();
            KeptLetters();
            _boot.OpenNotebook();
            yield return null;
            Assert.AreEqual("1 nova", Notebook.TextOf("cad-aba-car-sub"), "só a de hoje conta como nova");
            Assert.IsTrue(Notebook.NewMarkShown);

            yield return Tap(_keyboard.digit3Key);
            Assert.AreEqual(NotebookTab.Letters, Notebook.Tab);
            Assert.AreEqual("11 GUARDADAS · MAIS NOVA EM CIMA", Notebook.TextOf("cad-car-conta"));
            CollectionAssert.AreEqual(new[]
            {
                "Agatha Penrose|Pagamento · 60 xelins|9 de abril",
                "Irene Pascoe|Encomenda · A capela de Merrowby|8 de abril",
                "Família Ellery|Pagamento · 80 xelins|5 de abril",
                "Honor Pembroke|Bath · a pasta da galeria|5 de abril",
                "Lucy|Cartão de agradecimento|5 de abril",
                "Lucy Bunting|Pagamento · 30 xelins|4 de abril",
                "Agatha Penrose|Encomenda · A coruja de Brackenford|4 de abril",
            }, Notebook.Letters.Rows.Take(7).Select(r => r.From + "|" + r.Subject + "|" + r.Date).ToArray());
            Assert.IsFalse(Notebook.NewMarkShown);
            Assert.AreEqual("11 guardadas", Notebook.TextOf("cad-aba-car-sub"), "a carta aberta deixa de ser nova");
            Assert.AreEqual(0, Glasswright.Core.Notebook.LettersPage.NewCount(_boot.State, _boot.Content));

            Assert.AreEqual("CARTA 1 DE 11", Notebook.TextOf("cad-car-posicao"));
            StringAssert.StartsWith("Envio um vale postal de 60 xelins", Notebook.Letters.Sheet.Body);
            Assert.AreEqual("CARTA 12, PEÇAS 38, NÍVEL 10", Notebook.TextOf("cad-car-pe"));
            Assert.AreEqual("Ver a encomenda", Notebook.TextOf("cad-car-enc-texto"));
            Assert.AreEqual("Q E aba \u2190 \u2192 carta \u2191\u2193 lista Enter ver a encomenda Esc fechar", Notebook.HintText);

            yield return Tap(_keyboard.leftArrowKey);
            Assert.AreEqual(0, Notebook.Letters.Selected, "a lista não dá a volta");
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual("Merrowby-on-Sea, 8 de abril de 1907", Notebook.TextOf("cad-car-local"));
            Assert.AreEqual("CAPELA DE MERROWBY", Notebook.TextOf("cad-car-pe"));
            for (var i = 0; i < 3; i++) yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual("PADARIA DA LUCY", Notebook.TextOf("cad-car-pe"));
            Assert.IsNull(Notebook.TextOf("cad-car-saudacao"), "o cartão da Lucy não tem saudação");
            for (var i = 0; i < 3; i++) yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual("Cartão do Sr. Hale", Notebook.Letters.Rows.First(r => r.Index == 7).Subject);
            Assert.AreEqual("Merrowby Glass Co. · 3 de abril", Notebook.TextOf("cad-car-local"));
            Assert.AreEqual("À oficina da Ada,", Notebook.TextOf("cad-car-saudacao"));
            Assert.AreEqual("Q E aba \u2190 \u2192 carta \u2191\u2193 lista Esc fechar", Notebook.HintText, "sem encomenda, sem o Enter");
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(NotebookTab.Letters, Notebook.Tab);
        }

        [UnityTest]
        public IEnumerator Tabs_HoldTheirNames([Values("pt-BR", "en", "es")] string language)
        {
            yield return LoadScene();
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(language);
            yield return null;
            yield return Tap(_keyboard.yKey);
            yield return null;
            var tabs = Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None)
                .Select(d => d.rootVisualElement?.Q(className: "gw-cad__abas")).First(e => e != null)
                .Query(className: "gw-cad__aba").ToList();
            Assert.AreEqual(4, tabs.Count);
            foreach (var tab in tabs)
                foreach (var label in tab.Query<Label>().ToList())
                {
                    var text = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                    Assert.LessOrEqual(label.layout.x + text.x, tab.layout.width - 4, label.text);
                }
        }

        [UnityTest]
        public IEnumerator BigText_ScrollsWhatDoesNotFit()
        {
            yield return LoadScene();
            KeptLetters();
            _boot.OpenNotebook();
            yield return Tap(_keyboard.digit3Key);
            yield return null;
            var left = Notebook.PageOf("cad-esq");
            var letter = Notebook.PageOf("cad-car-corpo");
            Assert.AreEqual(0f, left.verticalScroller.highValue, 1f, "no tamanho normal nada rola");
            Assert.AreEqual(0f, letter.verticalScroller.highValue, 1f);

            _boot.State.Options[Glasswright.Core.Options.OptionsCatalog.TextSize] = "200";
            for (var i = 0; i < 4; i++) yield return null;
            Assert.Greater(left.verticalScroller.highValue, 50f, "a lista passa do pé da página");
            for (var i = 0; i < 6; i++) yield return Tap(_keyboard.downArrowKey);
            yield return null;
            Assert.Greater(left.scrollOffset.y, 0f, "a carta escolhida fica à vista");

            Assert.Greater(letter.verticalScroller.highValue, 1f, "a carta comprida também");
            yield return Tap(_keyboard.pageDownKey);
            Assert.Greater(letter.scrollOffset.y, 0f, "PageDown rola a carta");
            yield return Tap(_keyboard.pageUpKey);
            Assert.AreEqual(0f, letter.scrollOffset.y, 0.5f);
        }

        [UnityTest]
        public IEnumerator LettersTab_EnterOpensTheOrderOfTheLetter()
        {
            yield return LoadScene();
            KeptLetters();
            _boot.OpenNotebook();
            Notebook.OpenTab(NotebookTab.Letters);
            Notebook.SelectLetter(6);
            yield return null;
            Assert.AreEqual("ESCOLA PARA MOÇAS · BRACKENFORD", Notebook.TextOf("cad-car-pe"));
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(NotebookTab.Orders, Notebook.Tab);
            Assert.AreEqual("E03", Notebook.Orders.Selected);
        }

        [UnityTest]
        public IEnumerator LettersTab_Empty_SaysWhatIsKeptThere()
        {
            yield return LoadScene();
            _boot.OpenNotebook();
            Notebook.OpenTab(NotebookTab.Letters);
            Assert.AreEqual("NENHUMA GUARDADA", Notebook.TextOf("cad-car-conta"));
            Assert.AreEqual("0 guardadas", Notebook.TextOf("cad-aba-car-sub"));
            StringAssert.StartsWith("As cartas lidas ficam guardadas aqui", Notebook.TextOf("cad-car-nota"));
            Assert.AreEqual("Nenhuma carta guardada ainda.", Notebook.TextOf("cad-car-vazio"));
            Notebook.MoveFocus(1);
            Assert.AreEqual(0, Notebook.Letters.Selected);
        }

        [UnityTest]
        public IEnumerator CraftTab_ShowsTheCashBookTheTitleAndTheWindows()
        {
            yield return LoadScene();
            MissingGlass(0);
            var s = _boot.State;
            s.Prestige = 35;
            s.Ledger.Clear();
            void Pay(int amount, LedgerReason reason, params string[] ids)
            {
                s.Coins += amount;
                LedgerFlow.Record(s, amount, reason, ids.ToList());
            }
            s.Coins = 0;
            for (var i = 0; i < 6; i++) Pay(10, LedgerReason.Voucher);
            Pay(30, LedgerReason.OrderPayment, "E01");
            Pay(110, LedgerReason.GalleryVoucher);
            Pay(-60, LedgerReason.Purchase);
            _boot.OpenNotebook();
            yield return null;
            Assert.AreEqual("caixa e obras", Notebook.TextOf("cad-aba-ofi-sub"));

            yield return Tap(_keyboard.digit4Key);
            Assert.AreEqual(NotebookTab.Craft, Notebook.Tab);
            var page = Notebook.Craft;
            Assert.AreEqual("LIVRO-CAIXA", Notebook.TextOf("cad-ofi-livro-cab"));
            Assert.AreEqual(8, page.Ledger.Count);
            Assert.AreEqual("1 lançamento mais antigo nas folhas de trás", page.Older);
            CollectionAssert.AreEqual(new[]
            {
                "A janela da cozinha · Lucy Bunting|+30|90", "Galeria Pembroke · vale|+110|200", "Compra|\u221260|140",
            }, page.Ledger.Skip(5).Select(r => r.Reason + "|" + r.Amount + "|" + r.Balance).ToArray());
            StringAssert.IsMatch(@"^\d+ abr\.$", page.Ledger[0].Date);
            StringAssert.Contains("140 xelins", page.Tin);
            CollectionAssert.AreEqual(new[] { true, true, false, false, false, false, false }, page.Rosettes);
            Assert.AreEqual("<b>Oficial de vitrais.</b> Cada entrega bem-feita aumenta o nome da oficina. O próximo: Vitralista de bairro.",
                Notebook.TextOf("cad-ofi-nome"));
            Assert.AreEqual("3 DE 6", Notebook.TextOf("cad-ofi-janelas-conta"));
            CollectionAssert.AreEqual(new[] { null, null, null, "em obra", "?", "?" }, page.Windows.Select(w => w.Mark).ToArray());
            Assert.IsNotNull(page.Windows[0].Picture);
            Assert.AreEqual("A capela de Merrowby", page.Lessons.Last().Key);
            Assert.AreEqual("Vidro opalescente e a grande luz.", page.Lessons.Last().Value);
            Assert.AreEqual("Q E aba Esc fechar", Notebook.HintText);

            yield return Tap(_keyboard.enterKey);
            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual(NotebookTab.Craft, Notebook.Tab, "nada a escolher nesta aba");
        }

        [UnityTest]
        public IEnumerator CraftTab_NewGameWithRelaxedGlass_HidesTheTitle()
        {
            yield return LoadScene();
            _boot.State.GlassMode = GlassMode.Relax;
            _boot.OpenNotebook();
            Notebook.OpenTab(NotebookTab.Craft);
            StringAssert.StartsWith("Nenhum lançamento ainda.", Notebook.TextOf("cad-ofi-livro-vazio"));
            Assert.IsNull(Notebook.TextOf("cad-ofi-nome-cab"));
            Assert.AreEqual(0, Notebook.Craft.Rosettes.Count);
            Assert.AreEqual("0 DE 6", Notebook.TextOf("cad-ofi-janelas-conta"));
            Assert.AreEqual("Cada encomenda ensina uma coisa nova.", Notebook.TextOf("cad-ofi-sei-vazio"));
        }

        [UnityTest]
        public IEnumerator Enter_TakesToTheStep_AndEscLeavesTheFocusOnTheNotebook()
        {
            yield return LoadScene();
            MissingGlass(0);
            _boot.House.Find(RoomIds.Shop).Station("cad").Activate();
            Assert.IsTrue(Notebook.Shown, "HTML: a estação cad abre o caderno");
            yield return null;
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(Notebook.Shown);
            yield return null;
            Assert.IsNull(_boot.Owner.Top);
            Assert.IsFalse(_boot.Pause.Shown, "o Esc que fechou não abre a pausa");
            Assert.AreSame(_boot.House.Find(RoomIds.Shop).Station("cad"), _boot.Input.Focused);

            _boot.OpenNotebook();
            yield return null;
            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(Notebook.Shown);
            Assert.AreEqual(RoomIds.Workshop, _boot.Navigation.Current, "a pasta da galeria fica na oficina");
            Assert.AreSame(_boot.House.Find(RoomIds.Workshop).Station("cav"), _boot.Input.Focused);
        }

        [UnityTest]
        public IEnumerator OrderGlassHere_PaysAndShowsTheGlassOnTheWay()
        {
            yield return LoadScene();
            MissingGlass(67); // o pedido arredonda cada cor a 0,2 m² para cima: 60, não os 53 do balcão
            _boot.State.Measured = true;
            _boot.State.GlassCoAccount = true;
            _boot.OpenNotebook();
            Assert.AreEqual("Pedir o vidro · 60 xelins", Notebook.TextOf("cad-ir-texto"));
            Assert.AreEqual("Onde: daqui mesmo · o Sr. Tobin traz amanhã cedo", Notebook.TextOf("cad-onde"));
            Notebook.ChooseStep();
            Assert.IsFalse(Notebook.Shown);
            Assert.AreEqual(7, _boot.State.Coins);
            Assert.IsNotNull(_boot.State.Glass.Ordered);
            Assert.IsNotNull(_boot.Reading.Active, "a legenda do pedido");
            yield return null;
            yield return null;

            _boot.OpenNotebook();
            var page = Notebook.Today;
            Assert.AreEqual(1, page.Arrivals.Count);
            StringAssert.Contains("0,2 m² de rubis", page.Arrivals[0].Content);
            StringAssert.StartsWith("Charrete do Sr. Tobin · ", page.Arrivals[0].Line);
            Assert.AreEqual("O vidro que faltava está pago. A charrete traz amanhã cedo.", page.GlassNote);
        }
    }
}
