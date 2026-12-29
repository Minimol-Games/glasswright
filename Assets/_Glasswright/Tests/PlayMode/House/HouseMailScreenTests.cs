using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.Characters;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Framework.Picking;
using Glasswright.House;
using Glasswright.UI.House;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// C11 · a estação da correspondência abre a tela 3D da mesa do correio (vista de cima, ortográfica), com a pilha
    /// de cartas no canto; Esc volta à loja, e a mesa vazia marca o correio lido e volta sozinha. A carta da Ada vem ao
    /// centro, abre ("Abrir a carta"), mostra o texto de perto e "Ler e guardar" a lê.
    /// HTML: ln("correio") (camDef, n.refreshPile, enter, n.next, zoomRead, n.done1, n.finish), Pf → Ls, tv.
    /// </summary>
    public sealed class HouseMailScreenTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Gamepad>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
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

        private Hotspot MailStation() => _boot.House.Find(RoomIds.Shop).Station("cor");

        [UnityTest]
        public IEnumerator MailStation_OpensTheDeskWithThePile_EscGoesBackToTheShop()
        {
            yield return LoadScene();
            _boot.State.Mail.Clear();
            for (var i = 0; i < 6; i++) _boot.State.Mail.Add(MailItem.LetterFrom("ada2"));

            MailStation().Activate();

            Assert.AreEqual(ScreenIds.Mail, _boot.Navigation.Screen);
            var screen = _boot.House.CurrentScreen;
            Assert.IsNotNull(screen, "a tela da correspondência na cena");
            Assert.IsTrue(screen.gameObject.activeInHierarchy);
            foreach (var r in _boot.House.Rooms) Assert.IsFalse(r.gameObject.activeSelf, $"{r.Id} desligado");
            var cam = Camera.main;
            Assert.IsTrue(cam.orthographic, "vista de cima ortográfica (HTML: camDef.ortho)");
            Assert.AreEqual(0.525f, cam.orthographicSize, 1e-4f);
            Assert.That(Vector3.Angle(cam.transform.forward, Vector3.down), Is.LessThan(0.1f));
            Assert.AreEqual(4, screen.GetComponent<MailDeskView>().VisibleSheets, "a pilha mostra no máximo 4 folhas");

            // Na tela, Q/E não trocam de cômodo.
            _boot.State.VisitedRooms.Add(RoomIds.Workshop);
            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(ScreenIds.Mail, _boot.Navigation.Screen);

            yield return Tap(_keyboard.escapeKey);
            Assert.IsNull(_boot.Navigation.Screen);
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current);
            Assert.IsFalse(screen.gameObject.activeSelf, "a tela desliga ao voltar");
            Assert.IsFalse(cam.orthographic, "a loja volta em perspectiva");
            Assert.IsTrue(_boot.House.Find(RoomIds.Shop).gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator MailStation_EmptyDesk_MarksTheMailReadAndGoesBackAlone()
        {
            yield return LoadScene();
            _boot.State.Mail.Clear();
            _boot.State.MailDone = false;

            MailStation().Activate();
            Assert.AreEqual(0, _boot.House.CurrentScreen.GetComponent<MailDeskView>().VisibleSheets);

            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            Assert.IsTrue(_boot.State.MailDone, "a mesa vazia lê o correio do dia (HTML: n.finish)");
            Assert.AreEqual(ScreenIds.Mail, _boot.Navigation.Screen, "a tela espera 1,4 s antes de sair");

            yield return new WaitForSeconds(HouseBootstrap.MailLeaveDelay + 0.1f);
            Assert.IsNull(_boot.Navigation.Screen, "volta sozinha à loja");
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current);
        }

        [UnityTest]
        public IEnumerator MailDesk_AdaLetter_OpensReadsAndBringsTheNext()
        {
            yield return LoadScene();
            _boot.State.Mail.Clear();
            _boot.State.Mail.Add(new MailItem { Kind = MailKind.Ada });
            _boot.State.MailDone = false;

            MailStation().Activate();
            var desk = _boot.House.CurrentScreen.GetComponent<MailDeskView>();
            Assert.AreEqual(1, desk.VisibleSheets, "a carta espera na pilha");
            Assert.IsFalse(desk.Letter.gameObject.activeSelf);
            var home = desk.Spatula.position;
            Assert.AreEqual("CADERNO", desk.GetComponentInChildren<SignPaperView>().Shown, "a etiqueta do caderno");

            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            Assert.AreEqual(MailDeskStep.Ready, _boot.MailSession.Step, "a carta vem ao centro (HTML: n.next)");
            Assert.AreEqual(-0.19f, desk.transform.InverseTransformPoint(desk.Spatula.position).x, 1e-3f, "a espátula espera na aba");
            Assert.AreEqual("9A2A25", ColorUtility.ToHtmlStringRGB(desk.SealColor), "o lacre vermelho da Ada (HTML: GWdX.selo)");
            Assert.IsTrue(desk.Letter.gameObject.activeInHierarchy);
            Assert.AreEqual(0, desk.VisibleSheets, "a do centro sai da pilha");

            desk.Letter.Activate();
            Assert.AreEqual(MailDeskStep.Open, _boot.MailSession.Step);
            Assert.IsTrue(desk.Paper.gameObject.activeInHierarchy, "a carta aberta na mesa");
            Assert.IsFalse(desk.Letter.gameObject.activeSelf);
            Assert.AreEqual(home, desk.Spatula.position, "aberta a carta, a espátula volta ao descanso");
            var cam = Camera.main;
            Assert.AreEqual(0.324f, cam.orthographicSize, 1e-3f, "de perto para ler (HTML: zoomRead carta, zoom 1,62)");
            yield return null;
            yield return null;
            var paper = desk.Paper.GetComponent<LetterPaperView>();
            StringAssert.Contains("Merrowby", paper.PlaceText);
            StringAssert.StartsWith("— ", paper.SignatureText);
            Assert.AreEqual(3, paper.Paragraphs.Length, "os três parágrafos da Ada");
            Assert.IsNotNull(paper.Texture);

            desk.Paper.Activate();
            Assert.AreEqual(1, _boot.State.Ftue, "a carta da Ada abre o caderno (HTML: de.ftue = 1)");
            Assert.AreEqual(0.525f, cam.orthographicSize, 1e-3f, "volta à mesa inteira");

            // A mesa fica vazia: a carta da Lucy só vem com o Sr. Pell, na volta à loja (HTML: NV.carteiro).
            Assert.AreEqual(MailDeskStep.Done, _boot.MailSession.Step);
            _boot.Reading.Close(Time.realtimeSinceStartupAsDouble);
            _boot.GoBack();
            Assert.IsNull(_boot.Navigation.Screen);
            Assert.AreEqual(0, _boot.State.Mail.Count);
            yield return new WaitForSecondsRealtime(1.4f);
            Assert.AreEqual(CharacterId.Pell, _boot.Characters.Current);
            StringAssert.StartsWith("“Bom dia! A senhora é a nova vitralista?", _boot.Reading.Active?.Body.GetLocalizedString());
            Assert.AreEqual(2, _boot.State.Ftue);
            Assert.AreEqual("E01", _boot.State.Mail[0].OrderId);
            var clock = Time.realtimeSinceStartupAsDouble;
            _boot.Reading.Advance(clock + 5);
            _boot.Reading.Advance(clock + 10);
            Assert.IsNull(_boot.Characters.Current);
            Assert.AreEqual("Carta nova na <b>correspondência</b>.", _boot.Reading.Active?.Body.GetLocalizedString());
        }

        [UnityTest]
        public IEnumerator MailDesk_GamepadAlone_OpensAndAcceptsTheLetter_WithoutTheStick()
        {
            yield return LoadScene();
            var pad = InputSystem.AddDevice<Gamepad>();
            _boot.State.Mail.Clear();
            _boot.State.Mail.Add(MailItem.Order("E01"));
            _boot.State.Orders["E01"] = OrderStage.Letter;
            MailStation().Activate();
            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            Assert.AreSame(_boot.MailDeskView.Letter, _boot.Input.Focused, "HTML: Qn, o primeiro alvo da tela");
            for (var i = 0; i < 2; i++)
            {
                Press(pad.buttonSouth);
                yield return null;
                Release(pad.buttonSouth);
                yield return null;
            }
            Assert.AreEqual(OrderStage.Accepted, _boot.State.Orders["E01"]);
        }

        [UnityTest]
        public IEnumerator MailDesk_LucysOrderLetter_ShowsHerTextAndAccepts()
        {
            yield return LoadScene();
            _boot.State.Mail.Clear();
            _boot.State.Mail.Add(MailItem.Order("E01"));
            _boot.State.Orders["E01"] = OrderStage.Letter;

            MailStation().Activate();
            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            var desk = _boot.House.CurrentScreen.GetComponent<MailDeskView>();
            desk.Letter.Activate();
            yield return null;
            yield return null;

            var paper = desk.Paper.GetComponent<LetterPaperView>();
            Assert.AreEqual("Merrowby-on-Sea, 3 de abril de 1907", paper.PlaceText, "HTML: GWf bd0d84a6 com a data curta");
            StringAssert.StartsWith("Vitralista, aqui é a Lucy", paper.Paragraphs[0]);
            Assert.AreEqual("— Lucy, da padaria da esquina", paper.SignatureText);
            StringAssert.StartsWith("Padaria da Lucy · janela retangular|Paga 30 xelins na entrega", paper.CardText,
                "HTML: NV.fichaLetter l1 e l2 (pagaPrev com 45 peças)");
            Assert.AreEqual("MERROWBY|7.45 AM|AP 3 07", paper.PostmarkText, "HTML: GWselo com GWcarimbos.merrowby");
            Assert.AreEqual("Aceitar a encomenda", desk.Paper.Verb.GetLocalizedString(), "HTML: carta.btnAceitar");
            Assert.IsTrue(desk.AttachmentShown, "o esboço vem junto da carta da cidade (HTML: n.att = attP)");
            var attachment = _boot.House.CurrentScreen.GetComponentInChildren<AttachmentPaperView>();
            Assert.AreEqual(LetterAttachment.Sketch, attachment.Kind);
            Assert.AreEqual("esboço da Lucy", attachment.Text, "HTML: drawSketch, GWf 6e15604d");
            Assert.IsTrue(desk.AttachmentClick.gameObject.activeInHierarchy, "o esboço se clica");
            Assert.AreSame(desk.Paper, desk.AttachmentClick.GetComponentInParent<Hotspot>(),
                "clicar no esboço é clicar na carta (HTML: rt obj [k, attP, attL])");

            desk.Paper.Activate();
            Assert.IsFalse(desk.AttachmentShown, "o papel sai da mesa com a carta");
            Assert.IsFalse(desk.AttachmentClick.gameObject.activeSelf, "e a caixa de clique dele");
            Assert.AreEqual(OrderStage.Accepted, _boot.State.Orders["E01"]);
            var caption = _boot.Reading.Active;
            Assert.IsNotNull(caption, "a legenda do aceite (HTML: n.done1(msg))");
            StringAssert.StartsWith("Encomenda da <b>Lucy</b> aceita", caption.Body.GetLocalizedString());

            // HTML: n.finish espera a legenda (modal) e sai 0,15 s depois de ela fechar.
            yield return new WaitForSeconds(HouseBootstrap.MailLeaveDelay + 0.3f);
            Assert.AreEqual(ScreenIds.Mail, _boot.Navigation.Screen, "com a legenda na tela, a mesa não sai sozinha");
            Assert.IsTrue(caption.Modal, "a legenda vira modal na saída");
            _boot.Reading.Advance(Time.realtimeSinceStartupAsDouble);
            yield return new WaitForSeconds(HouseBootstrap.MailLeaveAfterCaption + 0.2f);
            Assert.IsNull(_boot.Navigation.Screen, "fechada a legenda, volta à loja");
        }

        [UnityTest]
        public IEnumerator MailDesk_ElleryLetter_ComesWithDavysNote()
        {
            yield return LoadScene();
            _boot.State.Mail.Clear();
            _boot.State.Mail.Add(MailItem.Order("E02"));
            _boot.State.Orders["E02"] = OrderStage.Letter;

            MailStation().Activate();
            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            var desk = _boot.House.CurrentScreen.GetComponent<MailDeskView>();
            Assert.IsFalse(desk.AttachmentShown, "fechada, a carta não mostra o papel");
            desk.Letter.Activate();
            yield return null;
            yield return null;

            Assert.IsTrue(desk.AttachmentShown);
            var attachment = _boot.House.CurrentScreen.GetComponentInChildren<AttachmentPaperView>();
            Assert.AreEqual(LetterAttachment.DavyNote, attachment.Kind);
            Assert.AreEqual("Desculpa|pela bola.|bilhete do Davy", attachment.Text, "HTML: drawDavy");
        }

        [UnityTest]
        public IEnumerator MailDesk_PostOrderLetter_ComesWithThePlan_SeeAndBack()
        {
            yield return LoadScene();
            _boot.State.Mail.Clear();
            _boot.State.Mail.Add(MailItem.Order("E03"));
            _boot.State.Orders["E03"] = OrderStage.Letter;

            MailStation().Activate();
            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            var desk = _boot.House.CurrentScreen.GetComponent<MailDeskView>();
            Assert.IsFalse(desk.Plan.gameObject.activeSelf, "fechada, a carta não mostra a planta");
            desk.Letter.Activate();
            yield return null;
            yield return null;

            Assert.IsTrue(desk.Plan.gameObject.activeSelf, "a planta vem junto da carta por correio (HTML: n.att = attL)");
            Assert.IsFalse(desk.AttachmentShown, "sem esboço nem bilhete na carta por correio");
            var plan = desk.Plan.GetComponent<PlanPaperView>();
            Assert.AreEqual("PLANTA DE ENCOMENDA|BIBLIOTECA · ESCOLA PARA MOÇAS|78 cm|99 cm|Arco pleno em pedra calcária|"
                + "Entregar na estação de Brackenford|Biblioteca · Escola para Moças|Brackenford · Escala 1:10|"
                + "J. Hollis, arquiteto|março de 1907", plan.Text, "HTML: gwPlantaSVG com gwTx(\"planta\", \"E03\")");
            Assert.AreEqual("Ver a planta", desk.Plan.Verb.GetLocalizedString(), "HTML: GWt ed57e55f");

            desk.Plan.Activate();
            Assert.AreEqual("Voltar à carta", desk.Plan.Verb.GetLocalizedString(), "HTML: GWt a1e9297e");
            Assert.AreEqual(MailDeskStep.Open, _boot.MailSession.Step, "ver a planta não guarda a carta");
            desk.Plan.Activate();
            Assert.AreEqual("Ver a planta", desk.Plan.Verb.GetLocalizedString());

            desk.Paper.Activate();
            Assert.IsFalse(desk.Plan.gameObject.activeSelf, "a planta sai da mesa com a carta");
        }

        [UnityTest]
        public IEnumerator MailDesk_HalesCardThenLucysThanks_ShowTheirTextsAndCaptions()
        {
            yield return LoadScene();
            _boot.State.Day = 2;
            _boot.State.Mail.Clear();
            _boot.State.Mail.Add(MailItem.LetterFrom("hale"));
            _boot.State.Mail.Add(new MailItem { Kind = MailKind.Thanks, OrderId = "E01" });

            MailStation().Activate();
            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            var desk = _boot.House.CurrentScreen.GetComponent<MailDeskView>();
            desk.Letter.Activate();
            yield return null;
            yield return null;

            var paper = desk.Paper.GetComponent<LetterPaperView>();
            Assert.AreEqual("Merrowby Glass Co. · 3 de abril", paper.PlaceText, "HTML: NV.carta(\"hale\"), a data de ontem");
            Assert.AreEqual("MERROWBY|6.45 AM|AP 3 07", paper.PostmarkText, "HTML: a carta avulsa leva o carimbo adaCarta");
            Assert.AreEqual("À oficina da Ada,", paper.GreetingText);
            StringAssert.StartsWith("A janela da Lucy passou aqui", paper.Paragraphs[0]);
            Assert.AreEqual("Ler e guardar", desk.Paper.Verb.GetLocalizedString());

            desk.Paper.Activate();
            StringAssert.StartsWith("A <b>Merrowby Glass Co.</b> abriu a conta", _boot.Reading.Active.Body.GetLocalizedString(),
                "HTML: NV.cartaLida(\"hale\")");

            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            desk.Letter.Activate();
            yield return null;
            yield return null;
            Assert.AreEqual("Merrowby-on-Sea, 4 de abril de 1907", paper.PlaceText, "o agradecimento leva a data de hoje");
            StringAssert.StartsWith("Vitralista, escrevo com farinha", paper.Paragraphs[0]);
            Assert.AreEqual("Escrito de manhã cedo, entregue em mãos.", paper.TimeText, "HTML: o tempo explicado");
            Assert.AreEqual("Guardar na parede", desk.Paper.Verb.GetLocalizedString());

            desk.Paper.Activate();
            StringAssert.Contains("<b>Lucy</b>", _boot.Reading.Active.Body.GetLocalizedString());
        }

        [UnityTest]
        public IEnumerator MailDesk_AcceptingWithoutGlass_AddsTheGlassNote()
        {
            yield return LoadScene();
            var st = _boot.State;
            st.GlassMode = GlassMode.On;
            GlassFlow.Init(st, _boot.Content);
            foreach (var f in GlassFlow.Families) st.Glass.Stock.Set(f, 0);
            st.Mail.Clear();
            st.Mail.Add(MailItem.Order("E01"));
            st.Orders["E01"] = OrderStage.Letter;

            MailStation().Activate();
            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            var desk = _boot.House.CurrentScreen.GetComponent<MailDeskView>();
            desk.Letter.Activate();
            yield return null;
            desk.Paper.Activate();

            var body = _boot.Reading.Active.Body.GetLocalizedString();
            StringAssert.StartsWith("Encomenda da <b>Lucy</b> aceita", body);
            StringAssert.Contains(" Falta vidro: ", body, "HTML: NV.vidAvisoAceite (7ba13645)");
            StringAssert.EndsWith("depois da primeira entrega. Primeiro, a janela da Lucy.", body, "HTML: NV.lojaMotivo (90aae023)");
        }

        [UnityTest]
        public IEnumerator MailDesk_E03GuardedOnTheBoard_BringsAdasGlassNote()
        {
            yield return LoadScene();
            var st = _boot.State;
            st.Orders["E01"] = OrderStage.Accepted;
            st.CurrentOrder = "E01";
            st.Mail.Clear();
            st.Mail.Add(MailItem.Order("E03"));
            st.Orders["E03"] = OrderStage.Letter;

            MailStation().Activate();
            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            var desk = _boot.House.CurrentScreen.GetComponent<MailDeskView>();
            desk.Letter.Activate();
            yield return null;
            desk.Paper.Activate();
            StringAssert.StartsWith("Guardada no quadro. Falta ", _boot.Reading.Active.Body.GetLocalizedString());

            // HTML: Bt(4.5, NV.vidAda("ada.vidroE03")) e o Bt(0.4) do vidAda.
            yield return new WaitForSeconds((float)MailDesk.AdaGlassNoteAfterGuard + 0.2f);
            var note = _boot.Reading.Active.Body.GetLocalizedString();
            StringAssert.StartsWith("<i>Bilhete da Ada:</i> \u201CVidro bom a gente escolhe contra a luz", note, "GWf 9e08b7ed");
            StringAssert.EndsWith("na manh\u00E3 seguinte.\u201D \u2014 A.", note);
            Assert.IsTrue(st.Glass.Seen.Contains(MailDesk.AdaGlassNoteSeen));
        }

        [UnityTest]
        public IEnumerator MailDesk_AdasPostcard_TurnsOverToTheBack_AndGoesToTheNotebook()
        {
            yield return LoadScene();
            var st = _boot.State;
            st.Mail.Clear();
            st.Mail.Add(new MailItem { Kind = MailKind.Postcard });

            MailStation().Activate();
            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            var desk = _boot.House.CurrentScreen.GetComponent<MailDeskView>();
            Assert.IsTrue(desk.Postcard.gameObject.activeSelf, "o postal no lugar da carta");
            Assert.IsFalse(desk.Letter.gameObject.activeSelf);
            Assert.IsFalse(desk.PostcardTurned);
            Assert.AreEqual("Um postal. Vire para ler.", _boot.Captions.CurrentScreenHint, "HTML: correio hint(n), sub 1");

            // HTML: rt "Virar o postal" → n.sub 2 e Oe.caption(59e31744).
            desk.Postcard.Activate();
            yield return null;
            Assert.IsTrue(desk.PostcardTurned);
            Assert.AreEqual("O verso do postal \u00B7 Enter guarda no caderno", _boot.Captions.CurrentScreenHint, "o glifo do A no teclado");
            Assert.AreEqual("Cart\u00E3o-postal: meio penny. Selo de Eduardo VII e carimbo de Paris.",
                _boot.Reading.Active.Body.GetLocalizedString());
            var paper = desk.Postcard.GetComponent<Glasswright.UI.House.PostcardPaperView>();
            StringAssert.StartsWith("Paris, 4 de abril.", paper.Text);
            StringAssert.EndsWith("gaste sem culpa.", paper.Text, "fora do Aconchego, a prateleira e os xelins");
            Assert.AreEqual("PARIS|D\u00C9PART|AP 3 07", paper.PostmarkText);

            desk.Postcard.Activate();
            yield return null;
            Assert.AreEqual("Postal da Ada guardado no <b>caderno</b>, aba <b>Cartas lidas</b>.",
                _boot.Reading.Active.Body.GetLocalizedString());
            Assert.IsTrue(st.Notes.Contains("postal"));
            Assert.IsFalse(desk.Postcard.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator MailDesk_PaymentBundle_PullsTheString_AndTheBannerPutsTheCoinsInTheTin()
        {
            yield return LoadScene();
            var st = _boot.State;
            st.Mail.Clear();
            st.Mail.Add(new MailItem { Kind = MailKind.Payment, OrderId = "E01" });
            st.Pending.Add(new PendingPayment { OrderId = "E01", Total = 85, Mailed = true });
            var coins = st.Coins;

            MailStation().Activate();
            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            var desk = _boot.House.CurrentScreen.GetComponent<MailDeskView>();
            Assert.IsTrue(desk.Bundle.gameObject.activeSelf, "o maço no lugar da carta");
            Assert.IsFalse(desk.Letter.gameObject.activeSelf);
            Assert.IsTrue(desk.Bundle.transform.Find("Hand").gameObject.activeInHierarchy, "a mão na ponta do barbante (HTML: n.hand)");
            Assert.AreEqual("Puxe a ponta do barbante", _boot.Captions.CurrentScreenHint);

            // HTML: rt "Puxar o barbante" → Oe.banner(d86c77d8, recibo + total, "Guardar na lata").
            desk.Bundle.Activate();
            yield return null;
            var banner = _boot.Banner;
            Assert.IsNotNull(banner, "o banner ligado no House_Systems");
            Assert.AreEqual(MailDeskStep.Open, _boot.MailSession.Step, "o barbante solto");
            Assert.IsTrue(banner.Shown);
            Assert.AreEqual("Um bilhete junto com as moedas", banner.TitleText);
            yield return null;
            Assert.AreEqual(.66f, banner.TopFraction, .002f, "HTML: Oe.banner(…, \"66%\"), a borda de cima");
            Assert.LessOrEqual(banner.BottomFraction, 1.001f, "o botão fica na tela");
            StringAssert.StartsWith("Para a vitralista: 85 xelins, que eu contei duas vezes", banner.ReceiptText);
            StringAssert.StartsWith("85 xelins \u00B7 ", banner.TotalText, "o total e o nome da janela");
            Assert.AreEqual("Guardar na lata", banner.ButtonText);
            Assert.AreEqual(coins, st.Coins, "as moedas só vão à lata no botão");
            Assert.IsNull(_boot.Captions.CurrentScreenHint, "com o banner aberto a dica some (b_ com Oe.bannerCb)");

            banner.Press();
            yield return null;
            Assert.IsFalse(banner.Shown);
            Assert.AreEqual(coins + 85, st.Coins);
            Assert.AreEqual(0, st.Pending.Count);
            Assert.IsFalse(desk.Bundle.gameObject.activeSelf);
            Assert.AreEqual("Nada mais por hoje", _boot.Captions.CurrentScreenHint, "a mesa vazia");
        }

        [UnityTest]
        public IEnumerator MailDesk_GlassCoPackage_PullsTheString_AndPutsTheToolOnTheShelf()
        {
            yield return LoadScene();
            var st = _boot.State;
            st.Mail.Clear();
            st.Mail.Add(new MailItem { Kind = MailKind.Package, Package = new System.Collections.Generic.List<string> { "L05", "L04" } });
            st.PackagesMailed.Add("L05");
            st.PackagesMailed.Add("L04");
            var coins = st.Coins;

            MailStation().Activate();
            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            var desk = _boot.House.CurrentScreen.GetComponent<MailDeskView>();
            Assert.IsTrue(desk.Bundle.gameObject.activeSelf);

            // HTML: done do barbante com pres: "Chegou o pacote", pkgL e "Guardar".
            desk.Bundle.Activate();
            yield return null;
            var banner = _boot.Banner;
            Assert.IsTrue(banner.Shown);
            Assert.AreEqual("Chegou o pacote", banner.TitleText);
            Assert.AreEqual("Pano macio, Lupa \u00B7 da Merrowby Glass Co., para a prateleira da oficina\n"
                            + "<i>Papel pardo e barbante. O n\u00F3 \u00E9 do Sr. Hale: sai com um pux\u00E3o s\u00F3.</i>", banner.TotalText);
            Assert.IsFalse(banner.CoinShown, "o pacote não traz moedas");
            Assert.AreEqual("Guardar", banner.ButtonText);

            banner.Press();
            yield return null;
            CollectionAssert.AreEqual(new[] { "L05", "L04" }, st.NewTools);
            Assert.AreEqual(0, st.PackagesMailed.Count);
            Assert.AreEqual(coins, st.Coins);
            Assert.IsFalse(desk.Bundle.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator MailDesk_Record_PullsTheString_AndShowsTheFirmsNote()
        {
            yield return LoadScene();
            var st = _boot.State;
            st.Mail.Clear();
            st.Mail.Add(new MailItem { Kind = MailKind.Record, RecordIds = new System.Collections.Generic.List<string> { "padaria" } });

            MailStation().Activate();
            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            var desk = _boot.House.CurrentScreen.GetComponent<MailDeskView>();
            desk.Bundle.Activate();
            yield return null;
            var banner = _boot.Banner;
            Assert.AreEqual("Chegou o pacote", banner.TitleText);
            Assert.AreEqual("Valsa das Sete \u00B7 do Anjo Escrevente, de Londres, para a caixa de discos\n"
                            + "<i>\u201CCom os cumprimentos da casa. Agulha nova a cada face, e o disco dura uma vida.\u201D</i>", banner.TotalText);

            banner.Press();
            yield return null;
            Assert.IsFalse(banner.Shown);
            Assert.AreEqual(0, st.Mail.Count);
        }
    }
}
