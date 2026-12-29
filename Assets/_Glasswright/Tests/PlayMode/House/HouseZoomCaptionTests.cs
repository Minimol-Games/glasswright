using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Framework.Reading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>C01/C02 · legendas de perto (HTML: ge.st quadro, vidi, placa, cal, vitr, foto, vidros, forno, carroca, egua e muro).</summary>
    public sealed class HouseZoomCaptionTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Gamepad>();
            InputSystem.AddDevice<Mouse>();
        }

        public override void TearDown()
        {
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            base.TearDown();
        }

        private IEnumerator LoadScene(string locale)
        {
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(locale);
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            Assert.IsNotNull(_boot, "cena da casa sem o bootstrap");
            yield return null;
        }

        private string OpenCaption(string station)
        {
            _boot.House.Find(RoomIds.Shop).Station(station).Activate();
            var active = _boot.Reading.Active;
            Assert.IsNotNull(active, $"legenda de {station}");
            Assert.AreEqual(ReadingKind.Caption, active.Kind);
            var text = active.Body.GetLocalizedString();
            _boot.Unzoom();
            return text;
        }

        [UnityTest]
        public IEnumerator Sign_FollowsTheOrderAndTheGlassOnTheWay()
        {
            yield return LoadScene("pt-BR");

            Assert.AreEqual("A placa da porta. Virar para <b>Fechado</b> encerra o dia.", OpenCaption("placa"));

            _boot.State.CurrentOrder = "E01";
            _boot.State.Glass = new GlassState { Ordered = new GlassAmounts().Set("az", 0.2) };
            Assert.AreEqual(
                "A placa da porta. Virar para <b>Fechado</b> encerra o dia; a encomenda em produção espera."
                + " O Sr. Tobin traz o vidro amanhã cedo.",
                OpenCaption("placa"));
        }

        [UnityTest]
        public IEnumerator Calendar_LongDateAndTheOrderInProgress()
        {
            yield return LoadScene("pt-BR");
            _boot.State.Day = 1;
            Assert.AreEqual("quarta-feira, 3 de abril de 1907. Nada a caminho.", OpenCaption("cal"));

            _boot.State.Day = 4;
            _boot.State.CurrentOrder = "E02";
            Assert.AreEqual("segunda-feira, 8 de abril de 1907. Encomenda: <b>Pássaros na sala</b>. Nada a caminho.",
                OpenCaption("cal"));
        }

        [UnityTest]
        public IEnumerator Calendar_InEnglish()
        {
            yield return LoadScene("en");
            _boot.State.Day = 1;
            _boot.State.CurrentOrder = "E01";
            Assert.AreEqual("Wednesday, 3 April 1907. Commission: <b>The kitchen window</b>. Nothing on the way.", OpenCaption("cal"));
        }
    
        [UnityTest]
        public IEnumerator Window_IsWhole()
        {
            yield return LoadScene("pt-BR");
            Assert.AreEqual("<i>A vitrine da Ada.</i> A vitrine da Ada, inteira. Quando o sol da tarde bate nela, "
                + "o chão da loja se acende.", OpenCaption("vitr"));
        }

        [UnityTest]
        public IEnumerator Photo_ActFlipsToAdasHandwritingAndBack()
        {
            yield return LoadScene("en");
            var station = _boot.House.Find(RoomIds.Shop).Station("foto");
            var photo = station.GetComponent<Glasswright.House.PhotoView>();
            Assert.IsNotNull(photo, "foto sem o PhotoView");

            station.Activate();
            Assert.AreEqual("<i>“Summer of 1889: Ada, her master, an older apprentice, and you, nine years old, clinging"
                + " to the blue glass.”</i><br><size=83%>Behind you, the shop window, the same as today.</size>",
                _boot.Reading.Active.Body.GetLocalizedString());
            yield return null;
            yield return null;
            Assert.AreEqual(20, _boot.Captions.CaptionBottom, 1, "HTML: body.gwPaper #caption, bottom 1.2em");

            station.Activate();
            Assert.IsTrue(photo.Flipped);
            Assert.AreEqual("<i>“The best apprentice I ever had. The workshop was always a little bit yours.”</i>"
                + "<br><size=83%>On the back, Ada’s handwriting.</size>", _boot.Reading.Active.Body.GetLocalizedString());

            station.Activate();
            Assert.IsFalse(photo.Flipped);
            StringAssert.StartsWith("<i>“Summer of 1889", _boot.Reading.Active.Body.GetLocalizedString());
            _boot.Unzoom();
        }
    
        private string OpenWorkshopCaption(string station)
        {
            _boot.Navigation.Enter(RoomIds.Workshop);
            var h = _boot.House.Find(RoomIds.Workshop).Station(station);
            h.Activate();
            var text = _boot.Reading.Active.Body.GetLocalizedString();
            return text;
        }

        [UnityTest]
        public IEnumerator Stove_IsTheHtmlLine()
        {
            yield return LoadScene("pt-BR");
            Assert.AreEqual("<b>Fogão a lenha</b>: segura o frio de abril longe dos vidros. A chaleira da Ada mora em cima.",
                OpenWorkshopCaption("forno"));
            _boot.Unzoom();
        }

        [UnityTest]
        public IEnumerator GlassRack_NewArrivalAndGlassOnItsWay_ActClearsTheNewArrival()
        {
            yield return LoadScene("pt-BR");
            _boot.State.Glass ??= new GlassState();
            _boot.State.Glass.JustArrived = true;
            _boot.State.Glass.Ordered = new GlassAmounts().Set("rb", 0.6).Set("az", 0.25);
            const string ada = " <i>“Nunca jogue fora um retalho. Com as sobras você refaz um desenho inteiro, e a Honor, "
                + "lá em Bath, compra.”</i> — A.";
            _boot.State.Orders["E01"] = OrderStage.Delivered; // antes da 1ª janela a estante só responde com legenda (q_)

            Assert.AreEqual("<b>Chegou vidro</b> · Estante de vidros, folhas em pé por cor · a caminho: Rubis 0,6 m² · "
                + "Azuis 0,3 m²." + ada, OpenWorkshopCaption("vidros"));

            _boot.House.Find(RoomIds.Workshop).Station("vidros").Activate();
            Assert.IsFalse(_boot.State.Glass.JustArrived, "o act apaga o novo");
            StringAssert.StartsWith("Estante de vidros, folhas em pé por cor · a caminho:",
                _boot.Reading.Active.Body.GetLocalizedString());
            _boot.Unzoom();
        }

        [UnityTest]
        public IEnumerator GlassRack_InEnglish_RelaxedWithAWindowBuilt()
        {
            yield return LoadScene("en");
            _boot.State.GlassMode = GlassMode.Relax;
            _boot.State.GalleryShownDesigns.Add("V01");
            Assert.AreEqual("Stock of sheets and offcuts. <i>“Never throw away an offcut. With the scraps you can make a "
                + "whole design again, and Honor, over in Bath, buys it.”</i> — A.", OpenWorkshopCaption("vidros"));
            _boot.Unzoom();
        }
    
        private string OpenYardCaption(string station)
        {
            _boot.Navigation.Enter(RoomIds.Yard);
            _boot.House.Find(RoomIds.Yard).Station(station).Activate();
            return _boot.Reading.Active.Body.GetLocalizedString();
        }

        [UnityTest]
        public IEnumerator Cart_DefaultWithGlassTomorrow_ThenTheCargo()
        {
            yield return LoadScene("pt-BR");
            _boot.State.Glass ??= new GlassState();
            _boot.State.Glass.Ordered = new GlassAmounts().Set("az", 0.2);
            Assert.AreEqual("A carroça do Sr. Tobin leva os caixotes grandes. O carteiro só leva cartas. "
                + "A charrete do Sr. Tobin traz o vidro amanhã cedo.", OpenYardCaption("carroca"));
            _boot.Unzoom();

            _boot.State.Glass.Cargo = new GlassAmounts().Set("rb", 0.6).Set("cl", 0.4);
            StringAssert.StartsWith("“Bom dia! Trouxe o seu vidro.", OpenYardCaption("carroca"), "HTML: o Sr. Tobin fala antes");
            var clock = Time.realtimeSinceStartupAsDouble;
            _boot.Reading.Advance(clock + 5);
            _boot.Reading.Advance(clock + 10);
            Assert.AreEqual("Na caçamba: Rubis 0,6 m² · Claros 0,4 m²", _boot.Reading.Active?.Body.GetLocalizedString());
            _boot.Unzoom();
        }

        [UnityTest]
        public IEnumerator Mare_CaptionThenPats_FirstIsTheNuzzleThenTobinByTheDay()
        {
            yield return LoadScene("en");
            _boot.State.Day = 1;
            Assert.AreEqual("Mr Tobin’s mare waits by the cart, in no hurry.", OpenYardCaption("egua"));

            var mare = _boot.House.Find(RoomIds.Yard).Station("egua");
            Assert.IsEmpty(mare.transform.Find("Model").GetComponentsInChildren<Renderer>(true),
                "HTML: a estação é uma caixa invisível; a égua que se vê é a da charrete");
            mare.Activate();
            Assert.AreEqual("<b>Hfff…</b> The mare noses at your hand. <i>A small pleasure, no reward.</i>",
                _boot.Reading.Active.Body.GetLocalizedString());
            mare.Activate();
            Assert.AreEqual("“The last delivery arrived in one piece. She and I took it slow.” <i>— Mr Tobin</i>",
                _boot.Reading.Active.Body.GetLocalizedString(), "F[(2 + 1) % 4]");
            yield return null;
            yield return null;
            Assert.AreEqual(110, _boot.Captions.CaptionBottom, 1, "HTML: #caption, bottom 6.5em de 17px");
            _boot.Unzoom();
        }
    
        [UnityTest]
        public IEnumerator DispatchWall_OffWhenEmpty_ThenNewestLabelFirst()
        {
            yield return LoadScene("pt-BR");
            _boot.Navigation.Enter(RoomIds.Yard);
            _boot.House.Find(RoomIds.Yard).Station("muro").Activate();
            Assert.IsNull(_boot.House.Zoomed, "muro vazio: a estação fica desligada");

            _boot.State.Orders["E01"] = OrderStage.Delivered;
            _boot.State.DispatchDay["E01"] = 2;
            _boot.State.Orders["E03"] = OrderStage.Delivered;
            _boot.State.DispatchDay["E03"] = 5;
            _boot.State.GallerySold["v04|radial|100"] = 7;
            Assert.AreEqual("<b>O muro dos despachos.</b> Uma etiqueta para cada caixote que saiu daqui.<br>"
                + "Bath · Galeria Pembroke · <i>Pavão</i> · 11 de abril<br>"
                + "Brackenford · <i>Coruja e lua</i> · 9 de abril<br>"
                + "Padaria da Lucy · <i>Trigo e sol</i> · 4 de abril", OpenYardCaption("muro"));
            _boot.Unzoom();
        }

        [UnityTest]
        public IEnumerator DispatchWall_OneLabelForEachCrate_UpToTwelve()
        {
            yield return LoadScene("pt-BR");
            _boot.Navigation.Enter(RoomIds.Yard);
            yield return null;
            Assert.AreEqual(0, _boot.DispatchWall.Shown, "nada saiu");
            _boot.State.Orders["E01"] = OrderStage.Delivered;
            _boot.State.GallerySold["v04|radial|100"] = 7;
            yield return null;
            Assert.AreEqual(2, _boot.DispatchWall.Shown);
            Assert.AreEqual("Padaria da Lucy", _boot.DispatchWall.TextOf(0));
            Assert.AreEqual("Bath|Galeria Pembroke", _boot.DispatchWall.TextOf(1));
            Assert.IsNotNull(_boot.DispatchWall.Texture);

            _boot.Navigation.Enter(RoomIds.Shop);
            yield return null;
            for (var i = 0; i < 14; i++) _boot.State.GallerySold["v04|classico|" + i] = 8;
            _boot.Navigation.Enter(RoomIds.Yard);
            yield return null;
            Assert.AreEqual(12, _boot.DispatchWall.Shown, "HTML: L.slice(0, 12)");
            Assert.AreEqual("Padaria da Lucy", _boot.DispatchWall.TextOf(0), "o painel volta preenchido");
        }

        [UnityTest]
        public IEnumerator DispatchWall_InEnglish_ShortDateWithoutDe()
        {
            yield return LoadScene("en");
            _boot.State.Orders["E02"] = OrderStage.Delivered;
            _boot.State.DispatchDay["E02"] = 2;
            Assert.AreEqual("<b>The dispatch wall.</b> One label for every crate that left from here.<br>"
                + "The Ellerys’ house · <i>Birds on a branch</i> · 4 April", OpenYardCaption("muro"));
            _boot.Unzoom();
        }
    
        [UnityTest]
        public IEnumerator Board_EmptyThenDeliveredThenPinned()
        {
            yield return LoadScene("pt-BR");
            Assert.AreEqual("Quadro vazio. As cartas que você guardar aparecem aqui.", OpenShopCaption("quadro"));
            _boot.Unzoom();

            _boot.State.Orders["E01"] = OrderStage.Delivered;
            _boot.State.Orders["E02"] = OrderStage.Delivered;
            Assert.AreEqual("Duas janelas entregues no quadro. A próxima chega pelo correio.", OpenShopCaption("quadro"));
            _boot.Unzoom();

            _boot.State.CurrentOrder = "E05";
            _boot.State.Accepted = true;
            Assert.AreEqual("Encomenda de <b>Irene Pascoe</b> presa no quadro: “" + Title("E05") + "”.",
                OpenShopCaption("quadro"));
            _boot.Unzoom();
        }

        [UnityTest]
        public IEnumerator Board_InEnglish_GuardedLetterShortOfGlassThenReady()
        {
            yield return LoadScene("en");
            _boot.State.GlassMode = GlassMode.On;
            _boot.State.Glass ??= new GlassState();
            _boot.State.Glass.Stock = new GlassAmounts();
            _boot.State.Glass.Guarded.Add("E03");
            _boot.State.Glass.Ordered = new GlassAmounts().Set("az", 0.2);
            var need = _boot.Content.GlassNeed("E03");
            var caption = OpenShopCaption("quadro");
            StringAssert.StartsWith("“" + Title("E03") + "” · Pinned to the board. Still missing: ", caption);
            StringAssert.EndsWith(". The letter will wait; there’s no deadline. The glass is on its way.", caption);
            _boot.Unzoom();

            foreach (var f in need.Families) _boot.State.Glass.Stock.Set(f, need.Get(f));
            Assert.AreEqual("“" + Title("E03") + "” · The glass has arrived. You can accept now.", OpenShopCaption("quadro"));
            _boot.Unzoom();
        }

        [UnityTest]
        public IEnumerator Drawing_EmptyThenBeforeMeasuringThenMeasured()
        {
            yield return LoadScene("pt-BR");
            StringAssert.EndsWith("Por enquanto, a prancheta está vazia.", OpenShopCaption("vidi"));
            _boot.Unzoom();

            _boot.State.CurrentOrder = "E05";
            _boot.State.CurrentKind = OrderKind.City;
            Assert.AreEqual("<b>Desenho da encomenda</b> de “" + Title("E05") + "”: o desenho que Irene aprovou. "
                + "<b>Falta a medida do vão</b>: ela se tira na casa de Irene, com a fita.", OpenShopCaption("vidi"));
            _boot.Unzoom();

            _boot.State.Measured = true;
            StringAssert.Contains("O cartão em tamanho real (57 × 123 cm · ogiva) está na mesa da <b>oficina</b>.",
                OpenShopCaption("vidi"));
            _boot.Unzoom();
        }

        [UnityTest]
        public IEnumerator Drawing_InEnglish_LetterOrderRoundWindowSentByTheClient()
        {
            yield return LoadScene("en");
            _boot.State.CurrentOrder = "E09";
            _boot.State.CurrentKind = OrderKind.Letter;
            StringAssert.EndsWith("The full-size cartoon (Ø 90 cm) is on the <b>workshop</b> table. Measurements sent by The Treloars.",
                OpenShopCaption("vidi"));
            _boot.Unzoom();
        }

        [UnityTest]
        public IEnumerator Board_ActAcceptsTheGuardedLetterOnceTheGlassIsIn()
        {
            yield return LoadScene("pt-BR");
            var s = _boot.State;
            s.GlassMode = GlassMode.On;
            s.Glass ??= new GlassState();
            s.Glass.Stock = new GlassAmounts();
            s.Glass.Guarded.Add("E03");
            var board = _boot.House.Find(RoomIds.Shop).Station("quadro");

            OpenShopCaption("quadro");
            board.Activate();
            Assert.IsNull(s.CurrentOrder, "sem vidro o quadro não aceita");
            _boot.Unzoom();

            var need = _boot.Content.GlassNeed("E03");
            foreach (var f in need.Families) s.Glass.Stock.Set(f, need.Get(f));
            OpenShopCaption("quadro");
            board.Activate();
            Assert.AreEqual("E03", s.CurrentOrder);
            Assert.IsTrue(s.Accepted);
            CollectionAssert.DoesNotContain(s.Glass.Guarded, "E03");
            var city = LocalizationSettings.StringDatabase.GetLocalizedString("UI", "order.E03.city");
            Assert.AreEqual("Encomenda de <b>" + city + "</b> aceita: a planta traz as medidas. É só montar na <b>oficina</b>.",
                _boot.Reading.Active.Body.GetLocalizedString());
            _boot.Unzoom();
        }

        private string OpenShopCaption(string station)
        {
            _boot.Navigation.Enter(RoomIds.Shop);
            _boot.House.Find(RoomIds.Shop).Station(station).Activate();
            return _boot.Reading.Active.Body.GetLocalizedString();
        }

        private static string Title(string orderId) =>
            LocalizationSettings.StringDatabase.GetLocalizedString("UI", "order." + orderId + ".title");

        [UnityTest]
        public IEnumerator Blocked_GateTableAndReadMail_AnswerWithTheHtmlLine()
        {
            // HTML: q_ / Mw, antes de atravessar, abrir tela ou dar zoom.
            yield return LoadScene("pt-BR");
            Assert.AreEqual("Nada a buscar l\u00E1 fora por enquanto.", OpenYardCaption("portao"));

            _boot.State.CurrentOrder = "E01";
            _boot.State.Accepted = true;
            Assert.AreEqual("Falta medir a janela, na <b>Padaria da Lucy</b>. Saia pela porta da rua e escolha o lugar no mapa.",
                OpenWorkshopCaption("mesa"));

            _boot.Navigation.Enter(RoomIds.Shop);
            _boot.State.Day = 3; // sexta: "amanhã" vira "segunda" (NV.fds)
            _boot.State.MailDone = true;
            _boot.House.Find(RoomIds.Shop).Station("cor").Activate();
            Assert.AreEqual("Sem cartas novas hoje. O carteiro volta segunda \u00E0s nove.", _boot.Reading.Active.Body.GetLocalizedString());
            Assert.IsNull(_boot.Navigation.Screen, "a mesa do correio não abre");
        }

        [UnityTest]
        public IEnumerator TableVerb_FollowsTheSheetTheOrderAndThePanels()
        {
            // HTML: GWverboCasa (lençol, GWbloqMesa, painéis na mesa).
            yield return LoadScene("pt-BR");
            var table = _boot.House.Find(RoomIds.Workshop).Station("mesa");
            _boot.State.Sheets["mesa"] = 1;
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            Assert.AreEqual("Puxar o len\u00E7ol", table.Verb.GetLocalizedString(), "a mesa coberta");

            _boot.State.Sheets["mesa"] = 0;
            yield return null;
            Assert.AreEqual("Ver o que falta", table.Verb.GetLocalizedString(), "sem encomenda");

            _boot.State.Accepted = true;
            _boot.State.Measured = true;
            yield return null;
            Assert.AreEqual("Montar o vitral", table.Verb.GetLocalizedString());

            // O rótulo do foco: apagado só com a mesa bloqueada (HTML: #label.gwDim).
            _boot.Input.Focus(table);
            yield return null;
            Assert.IsFalse(_boot.Captions.VerbDimmed);
            _boot.State.Measured = false;
            yield return null;
            Assert.IsTrue(_boot.Captions.VerbDimmed, "por medir");
            _boot.State.Measured = true;

            _boot.State.Built = true;
            _boot.State.Panels = PanelsLocation.Table;
            yield return null;
            Assert.AreEqual("Levar ao caixote", table.Verb.GetLocalizedString());
        }
    }
}
