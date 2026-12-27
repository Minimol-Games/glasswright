using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Framework.Input;
using Glasswright.Framework.Rendering;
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
    /// E11 · as Opções pela pausa: as abas, a troca dos valores pelas teclas, a ajuda, a volta à casa e, na bancada, a mesa
    /// com as opções novas e surda às teclas enquanto a tela está aberta (HTML: T10).
    /// </summary>
    public sealed class HouseOptionsTests : InputTestFixture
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

        private const int PauseOptions = 6;

        [UnityTest]
        public IEnumerator PauseOptions_KeysChangeValuesAndTabs_AndEscGoesBackToTheHouse()
        {
            yield return LoadScene();
            _boot.OpenPause();
            Assert.AreEqual("Op\u00E7\u00F5es", _boot.Pause.ButtonText(PauseOptions));
            _boot.Pause.Press(PauseOptions);
            var view = _boot.OptionsScreen;
            Assert.IsTrue(view.Shown);
            Assert.IsFalse(_boot.Pause.Shown);
            Assert.AreEqual("Conversa na visita", view.Page.Rows[0].Name);
            CollectionAssert.AreEqual(new[] { "Eu fa\u00E7o", "A casa faz" }, view.Page.Rows[0].Values);
            Assert.AreEqual("Conversa na visita", view.Page.HelpName);
            yield return null;
            yield return null;
            Assert.AreEqual(InputLayer.Pause, _boot.Owner.Top, "a casa não responde por baixo");

            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(1, view.Page.Rows[1].Value);
            Assert.IsTrue(CraftFlow.IsAuto(_boot.State, CraftStage.Measure), "a medição passa para a casa");

            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(1, view.Page.Tab);
            Assert.AreEqual("Mesa de luz", view.Page.Rows[0].Name);
            for (var i = 0; i < 8; i++) yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual("Lupa", view.Page.HelpName);
            StringAssert.StartsWith("A oficina ainda n\u00E3o tem", view.Page.Missing);
            Assert.AreEqual(1, view.Page.Rows[8].Dimmed);

            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(view.Shown);
            yield return null;
            Assert.IsFalse(_boot.Pause.Shown, "HTML: NV.resume, direto à casa");
            Assert.IsNull(_boot.Owner.Top);
        }

        [UnityTest]
        public IEnumerator Accessibility_ColorAndMotion_ApplyAtOnce_AndTheBrightnessLeavesTheHousePanelsAlone()
        {
            yield return LoadScene();
            _boot.OpenPause();
            _boot.Pause.Press(PauseOptions);
            var view = _boot.OptionsScreen;
            yield return null;
            yield return null;
            Assert.IsFalse(ScreenCorrectionGlobals.CorrectsImage);
            Assert.IsFalse(HasFilter(view), "sem correção, sem filtro");

            yield return Tap(_keyboard.eKey);
            yield return Tap(_keyboard.eKey);
            Assert.AreEqual("Correção de cor (daltonismo)", view.Page.Rows[0].Name);
            CollectionAssert.AreEqual(new[] { "Nenhum", "Protanopia", "Deuteranopia", "Tritanopia" }, view.Page.Rows[0].Values);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual("protan", _boot.State.Options[OptionsCatalog.ColorCorrection]);
            Assert.IsTrue(_boot.ShownCorrection.CorrectsColor, "vale na hora");
            Assert.IsTrue(ScreenCorrectionGlobals.CorrectsImage);
            Assert.AreEqual(0.4789f, Shader.GetGlobalVector("_GwCorrectionG").x, 1e-6);
            Assert.IsTrue(HasFilter(view), "e nos painéis");
            yield return Tap(_keyboard.leftArrowKey);
            Assert.IsFalse(HasFilter(view));

            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual("Movimento reduzido", view.Page.HelpName);
            Assert.IsFalse(_boot.Characters.ReducedMotion);
            yield return Tap(_keyboard.leftArrowKey);
            Assert.IsTrue(_boot.Characters.ReducedMotion);
            Assert.IsTrue(_boot.GlassCo.ReducedMotion);

            yield return Tap(_keyboard.eKey);
            Assert.AreEqual("Brilho", view.Page.Rows[0].Name);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(1.1, _boot.ShownCorrection.Brightness, 1e-9);
            Assert.IsTrue(ScreenCorrectionGlobals.CorrectsImage);
            Assert.IsFalse(HasFilter(view), "HTML: na casa o brilho não mexe no texto");
        }

        private static bool HasFilter(Component view) =>
            view.GetComponent<UIDocument>().rootVisualElement.resolvedStyle.filter.Any();

        [UnityTest]
        public IEnumerator Bench_OptionsApplyOnTheWayBack_AndTheTableIgnoresTheKeys()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.ActiveBoard = new GalleryBoard { StainedGlass = "V02", Cut = "classico", Size = 48, Scale = "real", Pieces = 48, Value = 100 };
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            _boot.House.Find(RoomIds.Workshop).Station("mesa").Activate();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            _boot.Bench.Table.Pieces[0].Placed = true;
            var reference = _boot.Bench.Table.Reference.Pressed;

            yield return Tap(_keyboard.escapeKey);
            _boot.Pause.Press(PauseOptions);
            yield return null;
            yield return null;
            yield return Tap(_keyboard.eKey);
            yield return Tap(_keyboard.qKey);
            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(1, _boot.OptionsScreen.Page.Tab);
            Assert.AreEqual(reference, _boot.Bench.Table.Reference.Pressed, "Q não chega à mesa");
            for (var i = 0; i < 3; i++) yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual("exato", s.Options["mesa.encaixe"]);
            var rig = Object.FindAnyObjectByType<Glasswright.Bench.Table.TableCameraRig>();
            Assert.IsFalse(rig.ReducedMotion);
            s.Options[OptionsCatalog.ReducedMotion] = "ligado";
            s.Options[OptionsCatalog.Brightness] = "120";

            var before = _boot.Bench.Table;
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(_boot.BenchOpen);
            Assert.AreNotSame(before, _boot.Bench.Table, "a mesa reabre com as opções novas");
            Assert.IsTrue(_boot.Bench.Table.Pieces[0].Placed, "no mesmo ponto");
            Assert.IsTrue(rig.ReducedMotion, "a câmera vai direto");
            Assert.IsFalse(rig.Model.Tilted, "HTML: GWTILT, sem o tampo inclinado");
            Assert.AreEqual(1.2f, Shader.GetGlobalFloat("_GwPanelBrightness"), 1e-6, "HTML: na bancada o brilho cobre o palco");
            yield return null;
            yield return null;
            Assert.IsFalse(_boot.Pause.Shown, "HTML: L.fechar volta à mesa");
            // O cartão de ferramenta nova (E08) pode abrir junto com a mesa e segura o input até fechar.
            var input = Object.FindAnyObjectByType<Glasswright.Bench.Table.TablePieceInput>();
            for (var i = 0; i < 300 && !input.isActiveAndEnabled; i++) yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(input.isActiveAndEnabled);
            Assert.IsFalse(input.Suspended);
            yield return Tap(_keyboard.qKey);
            Assert.AreNotEqual(reference, _boot.Bench.Table.Reference.Pressed, "a mesa volta a ouvir");
        }
    }
}
