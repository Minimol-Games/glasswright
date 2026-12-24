using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.Content;
using Glasswright.Core.House;
using Glasswright.Core.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// C13, D01 · a mesa da oficina abre a bancada da encomenda corrente por cima da casa, e o "Levantar da mesa" da
    /// pausa volta à oficina (HTML: GW.station, GW.openBench, GW.benchPause, GW.closeBench(!1)).
    /// </summary>
    public sealed class HouseBenchTests : InputTestFixture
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

        [UnityTest]
        public IEnumerator Table_OpensTheOrderBench_AndLeaveReturnsToTheWorkshop()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear(); // sem lençóis na oficina
            s.GlassMode = GlassMode.Off; // a mesa não espera o vidro
            s.Accepted = true;
            s.CurrentOrder = "E01";
            s.Orders["E01"] = OrderStage.Measured;
            s.Measured = true;
            s.Panels = PanelsLocation.None;
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;

            _boot.House.Find(RoomIds.Workshop).Station("mesa").Activate();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            Assert.IsTrue(_boot.BenchOpen, "HTML: GW.station → GW.benchFromHouse");
            Assert.AreEqual("E01", _boot.BenchOrder);
            Assert.IsNotNull(_boot.Bench.Table, "a mesa abriu");
            Assert.AreEqual(_boot.Content.OrderStainedGlass("E01").ToUpperInvariant(), _boot.Bench.Glass.Id);
            Assert.IsTrue(s.BenchOrders["E01"].Seed.HasValue, "o aceitar ou a abertura sorteiam a semente");
            Assert.IsFalse(_boot.House.CameraActive, "a câmera da bancada fica por cima");
            Assert.IsTrue(SceneManager.GetSceneByName("Bench").isLoaded);

            yield return Tap(_keyboard.escapeKey);
            var pause = _boot.Pause;
            Assert.IsTrue(pause.Shown, "HTML: GW.benchPause");
            Assert.IsTrue(pause.BenchMode);
            Assert.IsFalse(pause.ButtonShown(1), "sem o Caderno na bancada (.gwC)");
            Assert.IsTrue(pause.ButtonShown(4));
            Assert.AreEqual("Levantar da mesa", pause.ButtonText(4));

            pause.Press(4);
            Assert.IsFalse(_boot.BenchOpen);
            for (var i = 0; i < 300 && SceneManager.GetSceneByName("Bench").isLoaded; i++) yield return null;
            Assert.IsFalse(SceneManager.GetSceneByName("Bench").isLoaded, "a cena da bancada sai");
            Assert.IsTrue(_boot.House.CameraActive);
            Assert.AreEqual(RoomIds.Workshop, _boot.Navigation.Current);
            Assert.AreEqual(PanelsLocation.None, s.Panels, "levantar não acaba o vitral");
            yield return null;
            Assert.IsNull(_boot.Owner.Top, "a casa volta a responder");
        }
    
        [UnityTest]
        public IEnumerator FinishedOrder_IsBuilt_AndTheHouseSendsItToTheCrate()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.Sheets["cav"] = 1;
            s.GlassMode = GlassMode.Off;
            s.Accepted = true;
            s.CurrentOrder = "E01";
            s.Orders["E01"] = OrderStage.Measured;
            s.Measured = true;
            s.Panels = PanelsLocation.None;
            var level = s.ToolLevel;
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            _boot.OpenBench();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            Assert.IsTrue(_boot.BenchOpen);

            _boot.FinishBench(); // HTML: __gwHook.benchDone(e), 650 ms depois do polimento
            Assert.IsFalse(_boot.BenchOpen);
            Assert.IsTrue(s.Built);
            Assert.AreEqual(PanelsLocation.Table, s.Panels);
            Assert.AreEqual(OrderStage.Built, s.Orders["E01"]);
            Assert.AreEqual(level + 1, s.ToolLevel, "de.ferrNiv++");
            Assert.AreEqual(0, s.Sheets["cav"], "v7 BUG-1");
            Assert.AreEqual(RoomIds.Workshop, _boot.Navigation.Current);
            var panels = _boot.PanelCountText(Glasswright.Core.Windows.WindowPanels.Count(
                _boot.Content.StainedGlassShape("V01").Height));
            StringAssert.StartsWith("<b>Vitral montado.</b> " + panels + " sobre o cartão.", _boot.Reading.Active?.Body.GetLocalizedString());
            for (var i = 0; i < 300 && SceneManager.GetSceneByName("Bench").isLoaded; i++) yield return null;
            Assert.IsFalse(SceneManager.GetSceneByName("Bench").isLoaded);
        }
    }
}
