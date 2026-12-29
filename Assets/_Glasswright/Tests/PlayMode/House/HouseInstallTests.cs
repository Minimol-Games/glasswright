using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.Characters;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// C10 · a instalação: com o caixote na carroça, o alfinete do cliente abre o cômodo com os painéis encostados na
    /// parede, e um toque os põe no vão, de baixo para cima (HTML: ln("instal")).
    /// </summary>
    public sealed class HouseInstallTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Keyboard _keyboard;
        private Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Arrive(string orderId, string installOption = null, string puttyOption = null)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            yield return null;
            var s = _boot.State;
            s.Sheets.Clear();
            s.Mail.Clear();
            s.Day = 2;
            s.CurrentOrder = orderId;
            s.CurrentKind = OrderKind.City;
            s.Accepted = true;
            s.Measured = true;
            s.Panels = PanelsLocation.Cart;
            s.Orders[orderId] = OrderStage.Built;
            if (installOption != null) s.Options[CraftFlow.OptionId(CraftStage.Install)] = installOption;
            if (puttyOption != null) s.Options[CraftFlow.OptionId(CraftStage.Putty)] = puttyOption;
            _boot.House.Find(RoomIds.Shop).Station("porta").Activate();
            yield return null;
            _boot.MapView.Pin(orderId).Hotspot.Activate();
            yield return null;
        }

        private string Caption => _boot.Reading.Active?.Body.GetLocalizedString();

        private void CloseLine()
        {
            var clock = Time.realtimeSinceStartupAsDouble;
            for (var i = 0; i < 3 && _boot.Reading.Active != null; i++) _boot.Reading.Advance(clock += 5);
        }

        // Clica até a fala à vista dar lugar à próxima.
        private void NextLine()
        {
            var line = _boot.Reading.Active;
            var clock = Time.realtimeSinceStartupAsDouble;
            for (var i = 0; i < 3 && line != null && _boot.Reading.Active == line; i++) _boot.Reading.Advance(clock += 5);
        }

        private IEnumerator WaitForStep(InstallStep step)
        {
            var until = Time.realtimeSinceStartupAsDouble + 5;
            while (_boot.Installing.Step != step && Time.realtimeSinceStartupAsDouble < until) yield return null;
            Assert.AreEqual(step, _boot.Installing.Step);
        }

        [UnityTest]
        public IEnumerator LucysPin_WithTheCrateOnTheCart_OpensTheInstallation()
        {
            yield return Arrive("E01");
            Assert.AreEqual(ScreenIds.Install, _boot.Navigation.Screen, "HTML: St.go(\"instal\")");
            Assert.AreEqual("cozinha", _boot.VisitRoom.Id);
            StringAssert.StartsWith("“Ela vem em dois pedaços?", Caption, "HTML: VIS.E01.chega (395ee762)");
            Assert.IsFalse(_boot.VisitRoom.Window.gameObject.activeSelf, "sem as tábuas (HTML: H.boards.visible)");
            Assert.AreEqual(0.55f, _boot.InstallView.Panel(0).localPosition.x, 1e-4f, "encostado na parede");
            Assert.AreEqual("Encaixar os painéis", _boot.InstallView.PanelSpot.Verb.GetLocalizedString(), "6abfb797");
            Assert.IsFalse(_boot.InstallView.Panel(2).gameObject.activeSelf, "a janela da Lucy tem dois painéis");
        }

        [UnityTest]
        public IEnumerator OneTap_PutsThePanelsIn_FromTheBottomUp()
        {
            yield return Arrive("E01");
            CloseLine();
            _boot.InstallView.PanelSpot.Activate();
            Assert.AreEqual(1, _boot.Installing.PanelsPlaced);
            var bottom = _boot.InstallView.Panel(0).localPosition;
            Assert.AreEqual(-0.55f, bottom.x, 1e-4f);
            Assert.AreEqual(1.05f, bottom.y, 1e-4f, "o de baixo apoia no peitoril");
            Assert.AreEqual(0.55f + 0.3f, _boot.InstallView.Panel(1).localPosition.x, 1e-4f, "o de cima ainda espera");
            yield return WaitForStep(InstallStep.Putty);
            Assert.AreEqual(1.05f + 0.36f, _boot.InstallView.Panel(1).localPosition.y, 1e-3f);
        }

        [UnityTest]
        public IEnumerator TheHouseInstalls_ByItself_UpToTheCloth()
        {
            yield return Arrive("E02", "automatica");
            Assert.AreEqual("Encaixar os painéis e firmar de uma vez", _boot.InstallView.PanelSpot.Verb.GetLocalizedString(), "52c06e25");
            CloseLine();
            yield return WaitForStep(InstallStep.Cloth);
            Assert.AreEqual("O painel foi assentado no vão.", Caption, "HTML: NV.etapaDiz(\"inst\") (2d2e8cc4)");
        }

        private IEnumerator ReachThePutty(string puttyOption = null)
        {
            yield return Arrive("E01", puttyOption: puttyOption);
            CloseLine();
            _boot.InstallView.PanelSpot.Activate();
            yield return WaitForStep(InstallStep.Putty);
            yield return null;
        }

        private CaptionView Hud => Object.FindAnyObjectByType<CaptionView>();

        // O contorno na tela, numa fração da volta, mais para fora ou para dentro da janela.
        private Vector2 OnTheEdge(double turns, float towardCenter = 0)
        {
            var view = _boot.InstallView;
            var p = Camera.main.WorldToScreenPoint(view.PuttyPoint(PuttyOutline.RingAt(turns)));
            var c = Camera.main.WorldToScreenPoint(view.PuttySpot.transform.position);
            return Vector2.Lerp(p, c, towardCenter);
        }

        [UnityTest]
        public IEnumerator Mouse_AroundTheFrame_LaysThePutty_AndStampsTheSeal()
        {
            yield return ReachThePutty();
            Assert.AreEqual("2/3 · Massa: corra a faca pelo caixilho, sem pressa · 0%", Hud.CurrentScreenHint, "83be82a3");
            Move(_mouse.position, OnTheEdge(0.1));
            yield return null;
            Assert.IsTrue(_boot.InstallView.Knife.Shown, "HTML: a faca mostra onde vai pegar");
            Assert.AreEqual(0, _boot.Installing.Bead.Coverage, "sem apertar não entra massa");
            Press(_mouse.leftButton);
            yield return null;
            Assert.IsTrue(_boot.Installing.Knife.Attached);

            var start = Time.realtimeSinceStartupAsDouble;
            var halfway = false;
            while (_boot.Installing.Step == InstallStep.Putty && Time.realtimeSinceStartupAsDouble - start < 8)
            {
                Move(_mouse.position, OnTheEdge(0.1 + (Time.realtimeSinceStartupAsDouble - start) * 0.35, 0.05f));
                yield return null;
                if (halfway || _boot.Installing.Bead.Coverage < 0.5) continue;
                halfway = true;
                StringAssert.IsMatch("· 5\\d%$", Hud.CurrentScreenHint);
            }
            Assert.IsTrue(halfway);
            Assert.AreEqual(InstallStep.Cloth, _boot.Installing.Step, "HTML: n.GWcov >= 0.97");
            Assert.IsFalse(_boot.InstallView.Knife.Shown);
            Assert.AreEqual("MASSA DE UMA PASSADA", Hud.CurrentSeal, "c5090a42");
            Release(_mouse.leftButton);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Mouse_FarFromTheEdge_ATapTellsTheGesture()
        {
            yield return ReachThePutty();
            Move(_mouse.position, OnTheEdge(0.1, 1));
            yield return null;
            Assert.IsFalse(_boot.InstallView.Knife.Shown, "no meio do vidro a faca não aparece");
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            Assert.AreEqual(0, _boot.Installing.Bead.Coverage);
            Assert.AreEqual("Segure e corra a faca pela borda do vidro", Hud.CurrentScreenHint, "03ffb51e");
        }

        [UnityTest]
        public IEnumerator Key_Held_StopsAtEachQuarter()
        {
            yield return ReachThePutty();
            Assert.AreEqual("Massa no caixilho", _boot.Input.Focused.Verb.GetLocalizedString(), "de9c500c");
            for (var quarter = 1; quarter <= 4; quarter++)
            {
                Press(_keyboard.enterKey);
                yield return new WaitForSecondsRealtime(0.6f);
                if (quarter < 4) Assert.AreEqual(0.25 * quarter, _boot.Installing.Knife.Held, 1e-6, "HTML: n.GWkcap");
                Release(_keyboard.enterKey);
                yield return null;
            }
            Assert.AreEqual(InstallStep.Cloth, _boot.Installing.Step);
        }

        [UnityTest]
        public IEnumerator TheHousePutties_ByItself()
        {
            yield return ReachThePutty("automatica");
            Assert.AreEqual("A casa passa a massa", _boot.Input.Focused.Verb.GetLocalizedString(), "3eee25cc");
            yield return WaitForStep(InstallStep.Cloth);
            Assert.AreEqual("A massa foi passada em volta do vidro.", Caption, "HTML: NV.etapaDiz(\"massa\") (e6b367ec)");
        }

        private IEnumerator ReachTheReveal(string orderId)
        {
            yield return Arrive(orderId, "automatica");
            CloseLine();
            yield return WaitForStep(InstallStep.Revealed);
            yield return null;
        }

        private static BannerView Banner => Object.FindAnyObjectByType<BannerView>();

        [UnityTest]
        public IEnumerator TheClothFalls_ByItself_AndTheOrderIsDelivered()
        {
            yield return ReachThePutty("automatica");
            yield return WaitForStep(InstallStep.Cloth);
            var view = _boot.InstallView;
            Assert.IsTrue(view.Covered);
            Assert.AreEqual("Descobrir a janela", _boot.Input.Focused.Verb.GetLocalizedString(), "554de5d4");
            var at = Time.realtimeSinceStartupAsDouble;
            yield return WaitForStep(InstallStep.Revealed);
            Assert.AreEqual(1.5, Time.realtimeSinceStartupAsDouble - at, 0.25, "HTML: Bt(1.5, n.GWpanoCai)");
            Assert.IsFalse(view.Covered);
            Assert.IsTrue(view.Reveal.Shown, "o sol entra pela janela");
            Assert.AreEqual(220 * 4, view.Reveal.GetComponentInChildren<Glasswright.House.SunDust>().Mesh.vertexCount, "a poeira na luz (HTML: bh(220, r, 6))");
            Assert.AreEqual(OrderStage.Delivered, _boot.State.Orders["E01"], "HTML: NV.deliver");
            Assert.AreEqual(PanelsLocation.Installed, _boot.State.Panels);
            Assert.IsFalse(Hud.Visible, "HTML: body.gwContempla");
            var day = _boot.State.Day;
            _boot.GoBack();
            yield return null;
            Assert.AreEqual(day + 1, _boot.State.Day, "HTML: tv com n.step 98, o mesmo que \"Voltar para casa\"");
            Assert.IsTrue(Hud.Visible);
            Assert.IsTrue(_boot.DayCardScreen.Shown, "o cartão do dia");
            yield return new WaitForSecondsRealtime(0.5f);
            _boot.DayCardScreen.Press();
            yield return null;
            Assert.IsNull(_boot.Navigation.Screen);
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current, "de manhã, na loja");
        }

        [UnityTest]
        public IEnumerator ATap_UncoversTheWindow_RightAway()
        {
            yield return ReachThePutty("automatica");
            yield return WaitForStep(InstallStep.Cloth);
            _boot.Input.Focused.Activate();
            Assert.AreEqual(InstallStep.Revealed, _boot.Installing.Step);
        }

        [UnityTest]
        public IEnumerator Reveal_TheCatGoesToTheLight()
        {
            yield return ReachTheReveal("E01");
            var cat = _boot.VisitRoom.Story.transform.localPosition;
            Assert.AreEqual(-0.2f, cat.x, 1e-3f, "HTML: r.cx + 0,35");
            Assert.AreEqual(1.1f, cat.z, 1e-3f, "HTML: i + 1,9");
        }

        [UnityTest]
        public IEnumerator Reveal_SixSecondsOfLight_ThenTheClientSpeaks()
        {
            yield return ReachTheReveal("E05");
            Assert.IsNull(_boot.Characters.Current, "a janela sozinha (HTML: Oe.portrait(null))");
            var at = Time.realtimeSinceStartupAsDouble;
            CharacterExpression? silent = null;
            Color? light = null;
            while (_boot.Reading.Active == null && Time.realtimeSinceStartupAsDouble - at < 9)
            {
                if (_boot.Characters.Current == CharacterId.Irene)
                {
                    silent = _boot.Characters.Expression;
                    light = _boot.Characters.FloorLight;
                }
                yield return null;
            }
            Assert.AreEqual(CharacterExpression.Surprised, silent, "volta calada e surpresa (HTML: GWBinst.retrato)");
            Assert.AreEqual(CharacterExpression.Smile, _boot.Characters.Expression, "e fala sorrindo");
            Assert.IsNotNull(light, "a luz do vitral aos pés dela (HTML: GWRET.tinge)");
            Assert.AreEqual(0x6c, light.Value.r * 255, 4, "HTML: GWBinst.cor() da E05 = #6c6c7c");
            Assert.AreEqual(0x6c, light.Value.g * 255, 4);
            Assert.AreEqual(0x7c, light.Value.b * 255, 4);
            Assert.IsNotNull(_boot.Characters.FloorLight, "fica enquanto ela fala");
            Assert.AreEqual(7, Time.realtimeSinceStartupAsDouble - at, 0.4, "HTML: Bt(6, GWshowCard) e Bt(1, Oe.say)");
            StringAssert.StartsWith("“Você achou que o sino tocou sozinho?", Caption, "de2c813d");
        }

        [UnityTest]
        public IEnumerator Delivery_DavySpeaksForTheFamily_OnTiptoe()
        {
            yield return ReachTheReveal("E02");
            _boot.InstallView.AnywhereSpot.Activate();
            var until = Time.realtimeSinceStartupAsDouble + 3;
            while (_boot.Reading.Active == null && Time.realtimeSinceStartupAsDouble < until) yield return null;
            StringAssert.Contains("Davy:", Caption, "HTML: VIS.E02.fim (205e3b54)");
            Assert.AreEqual(CharacterId.Ellery, _boot.Characters.Current);
            Assert.IsTrue(_boot.Characters.FrontRaised, "HTML: GWFIG.davy(true)");
            NextLine();
            Assert.IsFalse(_boot.Characters.FrontRaised, "a segunda fala é da mãe");
        }

        [UnityTest]
        public IEnumerator Delivery_LinesThenTheCard_ThenHomeToANewDay()
        {
            yield return Arrive("E01", "automatica");
            var bench = new BenchOrderRecord();
            bench.Sheets[Glasswright.Core.Bench.Cuts.ColorFamily.Blues] = 1;
            _boot.State.BenchOrders["E01"] = bench;
            CloseLine();
            yield return WaitForStep(InstallStep.Revealed);
            yield return null;
            Assert.AreEqual("Ver o cartão", _boot.Input.Focused.Verb.GetLocalizedString(), "15bfec71");
            _boot.Input.Focused.Activate();
            Assert.IsTrue(Hud.Visible);
            yield return new WaitForSecondsRealtime(1.2f);
            StringAssert.StartsWith("“Olha só, o gato já achou a luz!", Caption, "HTML: VIS.E01.fim");
            StringAssert.EndsWith("“E esse vidro leitoso deixa a luz macia, como manhã de neblina.”", Caption, "HTML: GW10folhaFala");
            NextLine();
            StringAssert.StartsWith("Olha a minha mesa, toda colorida!", Caption, "HTML: NV.FALAS.cli.E01");
            NextLine();
            yield return null;
            Assert.IsTrue(Banner.Shown);
            Assert.IsTrue(Banner.IsCard, "HTML: Oe.banner(…, \"sideL\")");
            Assert.AreEqual("A janela está no lugar", Banner.TitleText, "53a5e96e");
            Assert.AreEqual("<span>Lucy manda os xelins amanhã, pelo correio.</span>".Replace("<span>", "").Replace("</span>", ""),
                Banner.TotalText.Replace("<span>", "").Replace("</span>", ""), "HTML: GWentregaCorpo");
            Banner.Press();
            yield return null;
            Assert.AreEqual(InstallStep.Done, _boot.Installing.Step);
            Assert.AreEqual("Voltar para casa", _boot.Input.Focused.Verb.GetLocalizedString(), "d1eb05ab");
            var day = _boot.State.Day;
            _boot.Input.Focused.Activate();
            Assert.AreEqual(day + 1, _boot.State.Day, "HTML: NV.goHomeNextDay");
        }

        [UnityTest]
        public IEnumerator Cozy_SkipsToTheCloth_AndWaitsForTheClick()
        {
            yield return Arrive("E05");
            CloseLine();
            yield return null;
            Press(_keyboard.sKey);
            yield return null;
            Release(_keyboard.sKey);
            Assert.AreEqual(InstallStep.Panels, _boot.Installing.Step, "só no Aconchego (HTML: GWinstalPular)");
            Assert.IsEmpty(_boot.Controls.PillTexts);

            _boot.State.PlayStyle = PlayStyle.Cozy;
            yield return null;
            Assert.AreEqual("S Pular", _boot.Controls.PillTexts[0], "c7284bd1");
            Press(_keyboard.sKey);
            yield return null;
            Release(_keyboard.sKey);
            Assert.AreEqual(InstallStep.Cloth, _boot.Installing.Step);
            Assert.AreEqual(_boot.Installing.PanelCount, _boot.Installing.PanelsPlaced);
            for (var i = 0; i < _boot.Installing.PanelCount; i++)
                Assert.AreEqual(-0.55f, _boot.InstallView.Panel(i).localPosition.x, 1e-3f, "painel " + i + " no vão");
            yield return new WaitForSecondsRealtime(1.8f);
            Assert.AreEqual(InstallStep.Cloth, _boot.Installing.Step, "HTML: a tecla S não marca a queda do pano");
        }

        [UnityTest]
        public IEnumerator Arrows_ChangeTheHour_WithTheWindowLit()
        {
            yield return ReachTheReveal("E01");
            Assert.AreEqual(HouseHour.Afternoon, _boot.State.Hour, "quem sai de manhã chega à tarde");
            Assert.IsEmpty(_boot.Controls.PillTexts, "a contemplação não tem pílulas");
            Assert.IsTrue(string.IsNullOrEmpty(_boot.Controls.BackText), "HTML: body.gwContempla #back");
            var afternoon = _boot.InstallView.Reveal.Sun.intensity;
            Press(_keyboard.rightArrowKey);
            yield return null;
            Release(_keyboard.rightArrowKey);
            yield return null;
            Assert.AreEqual(HouseHour.Night, _boot.State.Hour, "HTML: St.setHour(St.hour() + 1)");
            Assert.Less(_boot.InstallView.Reveal.Sun.intensity, afternoon * 0.5f);
            Assert.AreEqual(5 / System.Math.PI, _boot.VisitRoom.transform.Find("Lights/OvenLight").GetComponent<Light>().intensity, 1e-3,
                "HTML: n.oven à noite, sem o reforço da cozinha");
            Press(_keyboard.leftArrowKey);
            yield return null;
            Release(_keyboard.leftArrowKey);
            yield return null;
            Assert.AreEqual(HouseHour.Afternoon, _boot.State.Hour);
            _boot.Input.Focused.Activate();
            yield return null;
            Assert.AreEqual("← → Hora do dia", _boot.Controls.PillTexts[0], "78417146");
        }

        [UnityTest]
        public IEnumerator SecondInstallation_KeepsAdasNoteForLater()
        {
            yield return Arrive("E01", "automatica");
            _boot.State.StageRepeats[CraftStage.Install.ToString()] = 1;
            CloseLine();
            yield return WaitForStep(InstallStep.Revealed);
            Assert.IsFalse(_boot.State.CraftNoteShown, "com a tela da instalação aberta o bilhete não se perde");
        }

        [UnityTest]
        public IEnumerator GoBack_ReturnsToTheMap_AndStartsOverNextTime()
        {
            yield return Arrive("E05");
            CloseLine();
            _boot.InstallView.PanelSpot.Activate();
            _boot.GoBack();
            yield return null;
            Assert.AreEqual(ScreenIds.Map, _boot.Navigation.Screen, "HTML: backTo \"mapa\"");
            Assert.IsFalse(_boot.InstallView.Shown);
            Assert.AreEqual(PanelsLocation.Cart, _boot.State.Panels, "nada foi entregue");
            _boot.MapView.Pin("E05").Hotspot.Activate();
            yield return null;
            Assert.AreEqual(0, _boot.Installing.PanelsPlaced);
        }
    }
}
