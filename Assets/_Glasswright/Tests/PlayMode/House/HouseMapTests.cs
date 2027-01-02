using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// C12 · o mapa de Merrowby: a porta da rua abre a mesa do mapa com o destino pendente em foco, os alfinetes seguem
    /// as encomendas e o clique dá a legenda de cada destino (HTML: ln("mapa"), refreshPins, enter e os rt).
    /// </summary>
    public sealed class HouseMapTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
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

        private string Caption => _boot.Reading.Active?.Body.GetLocalizedString();

        [UnityTest]
        public IEnumerator StreetDoor_OpensTheMap_WithThePendingClientInFocus()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.Mail.Clear();
            s.Day = 2;
            s.CurrentOrder = "E01";
            s.CurrentKind = OrderKind.City;
            s.Accepted = true;
            s.Orders["E01"] = OrderStage.Accepted;
            _boot.House.Find(RoomIds.Shop).Station("porta").Activate();
            yield return null;
            Assert.AreEqual(ScreenIds.Map, _boot.Navigation.Screen, "HTML: porta → mapa");
            var map = _boot.MapView;
            Assert.IsNotNull(map);
            Assert.AreSame(map.Pin("E01").Hotspot, _boot.Input.Focused, "HTML: enter, a lupa no cliente pendente (Ch)");
            Assert.IsTrue(map.Pin("E01").Lit, "halo do destino pendente");
            Assert.IsFalse(map.Pin("E02").gameObject.activeSelf, "sem carta aceita, sem alfinete");
            Assert.AreEqual("Ir à Padaria da Lucy", map.Pin("E01").Hotspot.Verb.GetLocalizedString());
            var paper = map.GetComponentInChildren<Glasswright.UI.House.MapPaperView>();
            Assert.IsNotNull(paper.Texture, "HTML: ft(1500, 920, cw) na folha do mapa");
            Assert.AreEqual(1500, paper.Texture.width);
            Assert.AreEqual("Rua do Cais", paper.LabelText("mapa-rua-cais"), "HTML: 932bf596");
            Assert.AreEqual("planta da cidade · 1907", paper.LabelText("mapa-subtitulo"), "HTML: 5536525c");
            var tag = map.Pin("E01").GetComponentInChildren<Glasswright.UI.House.MapTagView>();
            Assert.AreEqual("Padaria da Lucy", tag.NameText, "HTML: z_ nome");
            Assert.AreEqual("visita e medição", tag.LineText, "HTML: k_ eeacc3b9");
            Assert.IsTrue(tag.Lit, "destino pendente: fundo creme");
            var home = map.Pin("casa").GetComponentInChildren<Glasswright.UI.House.MapTagView>();
            Assert.AreEqual("voltar para casa", home.LineText, "HTML: e8c0bcb1");
            Assert.IsFalse(home.Lit);

            _boot.TapMapPin("forn");
            yield return null;
            Assert.AreEqual("<b>Merrowby Glass Co. fechada por ora.</b> Só abre a conta da oficina depois da primeira entrega. Primeiro, a janela da Lucy.",
                Caption, "HTML: 10526889 com NV.lojaMotivo encurtado");
            _boot.Reading.Close(Time.realtimeSinceStartupAsDouble);

            s.Measured = true;
            _boot.TapMapPin("E01");
            yield return null;
            StringAssert.StartsWith("Janela medida.", Caption, "HTML: aab965b3");
            _boot.Reading.Close(Time.realtimeSinceStartupAsDouble);

            _boot.TapMapPin("casa");
            yield return null;
            Assert.IsNull(_boot.Navigation.Screen, "HTML: Voltar para casa (St.leave)");
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current);
        }

        [UnityTest]
        public IEnumerator Overlay_ShowsAdaWhereSheIs_ThePostcards_AndTheHint()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.Mail.Clear();
            s.Day = 2;
            s.CurrentOrder = "E01";
            s.CurrentKind = OrderKind.City;
            s.Accepted = true;
            s.Orders["E01"] = OrderStage.Accepted;
            s.Orders["E03"] = OrderStage.Delivered;
            _boot.House.Find(RoomIds.Shop).Station("porta").Activate();
            yield return null;
            var overlay = _boot.MapView.GetComponentInChildren<Glasswright.UI.House.MapOverlayView>();
            Assert.IsNotNull(overlay.Texture);
            Assert.AreEqual(TownMap.Home, overlay.AdaAt, "HTML: vindo da casa");
            Assert.AreEqual("Estação", overlay.LabelText("camada-estacao"));
            Assert.AreEqual("Cais", overlay.LabelText("camada-cais"));
            Assert.AreEqual("Brackenford", overlay.LabelText("postal-cidade-0"));
            Assert.IsNull(overlay.LabelText("postal-cidade-1"), "sem outra entrega para fora");
            var hint = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Label>(
                Object.FindAnyObjectByType<Glasswright.UI.Hud.CaptionView>().GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement, "screen-hint");
            Assert.AreEqual("Próxima parada: Padaria da Lucy (visita e medição)", hint.text);

            _boot.TapMapPin("E01");
            yield return null;
            Assert.AreEqual(ScreenIds.Visit, _boot.Navigation.Screen);
            _boot.GoBack();
            yield return null;
            Assert.AreEqual(ScreenIds.Map, _boot.Navigation.Screen);
            Assert.AreEqual("E01", overlay.AdaAt, "HTML: NV.mapaPos, de volta da visita");
        }

        [UnityTest]
        public IEnumerator LivingMap_Moves_AnswersThePointer_AndStandsStillWithReducedMotion()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.Mail.Clear();
            s.Day = 2;
            s.CurrentOrder = "E01";
            s.CurrentKind = OrderKind.City;
            s.Accepted = true;
            s.Orders["E01"] = OrderStage.Accepted;
            _boot.House.Find(RoomIds.Shop).Station("porta").Activate();
            yield return null;
            var living = _boot.MapView.GetComponentInChildren<Glasswright.UI.House.LivingMapView>();
            Assert.IsNotNull(living.Texture, "HTML: ft(750, 460) sobre o papel");
            var until = Time.unscaledTimeAsDouble + 1.5;
            while (Time.unscaledTimeAsDouble < until) yield return null;
            Assert.Greater(living.Life.Time, 1);
            Assert.Greater(living.Drawings, 2, "redesenha 10 vezes por segundo");

            // O clique no sino da capela, na posição dele na tela.
            var bell = LivingMapPlan.Bell;
            var sheet = living.transform;
            var world = sheet.TransformPoint((float)(bell.x / LivingMapPlan.Width - .5), (float)(.5 - bell.y / LivingMapPlan.Height), 0);
            var mouse = Mouse.current;
            Set(mouse.position, Camera.main.WorldToScreenPoint(world));
            yield return null;
            Press(mouse.leftButton);
            yield return null;
            Release(mouse.leftButton);
            yield return null;
            Assert.IsNotNull(living.Life.BellAt, "HTML: GWmv.brincar");

            s.Options[Glasswright.Core.Options.OptionsCatalog.ReducedMotion] = "ligado";
            yield return null;
            yield return null;
            var drawings = living.Drawings;
            until = Time.unscaledTimeAsDouble + .5;
            while (Time.unscaledTimeAsDouble < until) yield return null;
            Assert.AreEqual(drawings, living.Drawings, "parado, um desenho só");
        }

        [UnityTest]
        public IEnumerator Tag_LongName_EndsBeforeTheSeal([Values("pt-BR", "en", "es")] string language)
        {
            yield return LoadScene();
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(language);
            var s = _boot.State;
            s.Sheets.Clear();
            s.Mail.Clear();
            s.Day = 4;
            s.Orders["E05"] = OrderStage.Delivered;
            _boot.Navigation.Enter(RoomIds.Yard);
            yield return null;
            _boot.House.Find(RoomIds.Yard).Station("portao").Activate();
            for (var i = 0; i < 6; i++) yield return null;
            var tag = _boot.MapView.Pin("E05").GetComponentInChildren<Glasswright.UI.House.MapTagView>();
            Assert.IsTrue(tag.HasSeal);
            var root = tag.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement;
            var name = UnityEngine.UIElements.UQueryExtensions.Q(root, "etiqueta-nome").layout;
            Assert.Greater(name.width, 0);
            Assert.LessOrEqual(name.xMax, UnityEngine.UIElements.UQueryExtensions.Q(root, "etiqueta-selo").layout.xMin, tag.NameText);
        }

        [UnityTest]
        public IEnumerator Gate_OpensTheMap_DeliveredClientPointsToTheMemories()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.Mail.Clear();
            s.Day = 4;
            s.Orders["E01"] = OrderStage.Delivered;
            _boot.Navigation.Enter(RoomIds.Yard);
            yield return null;
            _boot.House.Find(RoomIds.Yard).Station("portao").Activate();
            yield return null;
            Assert.AreEqual(ScreenIds.Map, _boot.Navigation.Screen, "HTML: portão → mapa");
            Assert.AreSame(_boot.MapView.Pin(TownMap.Home).Hotspot, _boot.Input.Focused, "nada pendente: a lupa na oficina");

            // HTML: NV.selo na etiqueta e na cabeça; GWmv.acao na etiqueta em foco.
            var pin = _boot.MapView.Pin("E01");
            var tag = pin.GetComponentInChildren<Glasswright.UI.House.MapTagView>();
            Assert.IsTrue(tag.HasSeal, "o selo do cliente atendido");
            Assert.IsNotNull(pin.HeadColor);
            Color.RGBToHSV(pin.HeadColor.Value, out _, out var saturation, out _);
            Assert.Greater(saturation, 0.3f, "a cabeça na cor do vitral");
            Assert.IsFalse(_boot.MapView.Pin(TownMap.Home).GetComponentInChildren<Glasswright.UI.House.MapTagView>().HasSeal);
            Assert.AreEqual("entregue", tag.LineText);
            _boot.Input.Focus(pin.Hotspot);
            yield return null;
            Assert.AreEqual("ver a lembrança", tag.LineText, "HTML: 169f8ca2");
            Assert.IsTrue(tag.ShowsAction);
            _boot.Input.Focus(_boot.MapView.Pin(TownMap.Home).Hotspot);
            yield return null;
            Assert.AreEqual("entregue", tag.LineText, "sem o foco, a linha volta");

            _boot.TapMapPin("E01");
            yield return null;
            Assert.AreEqual("Padaria da Lucy · <b>entregue</b>. A lembrança está na parede de memórias.", Caption, "HTML: c6b38b50");
            Assert.AreEqual("E01", s.LastDestination, "HTML: de.lastDest = id");

            _boot.Reading.Close(Time.realtimeSinceStartupAsDouble);
            _boot.TapMapPin(TownMap.Home);
            yield return null;
            _boot.House.Find(RoomIds.Yard).Station("portao").Activate();
            yield return null;
            Assert.AreSame(_boot.MapView.Pin("E01").Hotspot, _boot.Input.Focused, "a lupa volta ao último destino");
        }
    }
}
