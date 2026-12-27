using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.Bench.Tools;
using Glasswright.Core.House;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.UI.Paper;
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
    /// E05 · as ferramentas da Ada: abrem pela prateleira e pelo quadro, usam e guardam, levam à Glass Co. e reveem as
    /// lições da bancada (HTML: SCR.ferr).
    /// </summary>
    public sealed class HouseToolShelfTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Keyboard _keyboard;
        private Gamepad _gamepad;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
        }

        private ToolShelfView Screen => _boot.ToolsScreen;

        private ToolShelfPage Page => Screen.Page;

        private IEnumerator Load()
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
            s.Coins = 90;
            s.OwnedTools.Clear();
            s.NewTools.Clear();
            s.Package.Clear();
            s.PackagesMailed.Clear();
            s.ToolCardsSeen.Clear();
        }

        // O pano na prateleira, a lupa nova e os montes pela forma pagos; a Glass Co. já aberta.
        private void Buy()
        {
            var s = _boot.State;
            foreach (var e in new[] { "E01", "E02" }) s.Orders[e] = OrderStage.Delivered;
            s.OwnedTools.AddRange(new[] { "L05", "L04", "L02" });
            s.NewTools.Add("L04");
            s.Package.Add("L02");
        }

        private IEnumerator Wait(float seconds)
        {
            var until = Time.unscaledTimeAsDouble + seconds;
            while (Time.unscaledTimeAsDouble < until) yield return null;
        }

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stations_OpenAdasKit_WithTheShopClosed()
        {
            yield return Load();
            var shop = _boot.House.Find(RoomIds.Shop);
            _boot.Navigation.Enter(RoomIds.Shop);
            shop.Station("prat").Activate();
            yield return null;
            Assert.IsTrue(Screen.Shown);
            Assert.AreEqual("NA PRATELEIRA · 3 FERRAMENTAS", Screen.TextOf("ferr-conta"));
            Assert.AreEqual("Mesa de luz", Screen.TextOf("ferr-nome"));
            Assert.AreEqual("Liga e desliga aqui", Screen.TextOf("ferr-chama"));
            Assert.IsNull(Screen.TextOf("ferr-convite-nome"), "a Glass Co. ainda não abriu");
            Assert.IsNull(Screen.TextOf("ferr-licoes-cab"));
            Assert.IsNull(Screen.TextOf("ferr-rodape"));
            yield return Tap(_keyboard.gKey);
            Assert.IsTrue(Screen.Shown, "a tecla G não faz nada");
            yield return Tap(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(Screen.Shown);
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current, "o Esc não atravessa para a casa");

            _boot.Navigation.Enter(RoomIds.Workshop);
            _boot.House.Find(RoomIds.Workshop).Station("quadro").Activate();
            yield return null;
            Assert.IsTrue(Screen.Shown);
            yield return Tap(_keyboard.escapeKey);
        }

        [UnityTest]
        public IEnumerator NewTool_IsShown_UsedPutAway_AndTheOneOnTheWaySaysWhen()
        {
            yield return Load();
            Buy();
            _boot.OpenTools();
            yield return null;
            Assert.AreEqual("Lupa", Screen.TextOf("ferr-nome"));
            Assert.AreEqual("Tecla L", $"{Screen.TextOf("ferr-chama")} {Screen.TextOf("ferr-chama-tecla")}");
            Assert.AreEqual("Em uso na mesa", Screen.TextOf("ferr-chave-texto"));
            CollectionAssert.AreEqual(new[] { "Nova" }, Page.Tools.Where(t => t.Stamp != null).Select(t => t.Stamp));
            StringAssert.Contains("mais 2 ferramentas", Screen.TextOf("ferr-convite-texto"));

            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual("Guardada", Screen.TextOf("ferr-chave-texto"));
            Assert.AreEqual("desligada", _boot.State.Options["mesa.lupa"]);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual("comprada", _boot.State.Options["mesa.lupa"]);

            _boot.State.Day = 3;
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual("Montes pela forma", Screen.TextOf("ferr-nome"));
            Assert.IsNull(Screen.TextOf("ferr-chave-texto"), "a que vem não se guarda");
            Assert.AreEqual("PAGA, A CAMINHO", Screen.TextOf("ferr-vem-cab"));
            StringAssert.Contains("segunda", Screen.TextOf("ferr-vem"), "dia 3 é sexta");
            CollectionAssert.AreEqual(new[] { "cantos", "bordas", "miolo" }, Page.PictureCaptions);
            yield return Tap(_keyboard.escapeKey);
        }

        [UnityTest]
        public IEnumerator Gamepad_GoesToTheGlassCoOnTheMap()
        {
            yield return Load();
            Buy();
            _boot.OpenTools("L05");
            yield return null;
            yield return Tap(_gamepad.dpad.right);
            Assert.AreEqual("Lupa", Screen.TextOf("ferr-nome"));
            StringAssert.Contains("A usar ou guardar X ir à Glass Co. B voltar", Screen.HintText);
            yield return Tap(_gamepad.buttonWest);
            yield return null;
            Assert.IsFalse(Screen.Shown);
            Assert.AreEqual(ScreenIds.Map, _boot.Navigation.Screen);
        }

        [UnityTest]
        public IEnumerator Demo_Moves_SaysEachStep_AndStandsStillWithReducedMotion()
        {
            yield return Load();
            _boot.OpenTools();
            yield return null;
            var demo = Screen.Demo;
            Assert.IsTrue(demo.Playing);
            demo.Seek(.1);
            Assert.AreEqual("apagado: tudo parece pardo", demo.Caption);
            demo.Seek(.7);
            Assert.AreEqual("aceso: a cor verdadeira", demo.Caption);
            yield return null;
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(demo.Playing, "fechada, nada anda");

            _boot.State.Options[OptionsCatalog.ReducedMotion] = "ligado";
            yield return null;
            _boot.OpenTools();
            yield return null;
            Assert.IsFalse(demo.Playing);
            Assert.AreEqual("aceso: a cor verdadeira", demo.Caption, "a figura parada é a do instante 0,7");
            yield return Tap(_keyboard.escapeKey);
        }

        [UnityTest]
        public IEnumerator Lesson_OpensTheCard_AndComesBackToTheShelf()
        {
            yield return Load();
            _boot.State.ToolCardsSeen.Add(ToolCards.Get("espalhar").Group);
            _boot.OpenTools();
            yield return null;
            Assert.AreEqual("espalhar|Espalhar e Juntar", string.Join(",", Page.Lessons.Select(l => $"{l.Key}|{l.Value}")));
            Screen.OpenLesson("espalhar");
            yield return null;
            Assert.IsFalse(Screen.Shown);
            Assert.IsTrue(_boot.LessonCard.Shown);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(_boot.LessonCard.Shown, "antes de 0,6 s o cartão não fecha");
            yield return Wait((float)ToolCardQueue.ConfirmAfter + 0.1f);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_boot.LessonCard.Shown);
            Assert.IsTrue(Screen.Shown);
            Assert.AreEqual(1, _boot.State.ToolCardsSeen.Count, "rever não marca nada");
            yield return Tap(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(Screen.Shown);
        }
    }
}
