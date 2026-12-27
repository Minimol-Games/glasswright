using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.House;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// H · a troca dos atalhos nas Opções, aberta da bancada: a tecla nova, a troca com a que já a usava, a reservada, a
    /// desistência, o restaurar e a mesa que obedece às teclas novas (HTML: B, R.capturaTecla).
    /// </summary>
    public sealed class HouseShortcutsTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";
        private const int PauseOptions = 6;
        private const int BorderCell = 1;

        private HouseBootstrap _boot;
        private Keyboard _keyboard;
        private Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        private IEnumerator OpenBench()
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
            s.GlassMode = GlassMode.Off;
            s.ActiveBoard = new GalleryBoard { StainedGlass = "V02", Cut = "classico", Size = 48, Scale = "real", Pieces = 48, Value = 100 };
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            _boot.House.Find(RoomIds.Workshop).Station("mesa").Activate();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator Shortcuts_ChangedAtTheBench_WorkOnTheTable_AndRestoreBringsThemBack()
        {
            yield return OpenBench();
            var s = _boot.State;

            yield return Tap(_keyboard.escapeKey);
            _boot.Pause.Press(PauseOptions);
            yield return null;
            yield return null;
            yield return Tap(_keyboard.qKey);
            yield return Tap(_keyboard.qKey);
            var view = _boot.OptionsScreen;
            Assert.AreEqual((int)OptionTab.Controls, view.Page.Tab);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(BorderCell, view.Page.Shortcuts.Focused);
            Assert.AreEqual("Ver s\u00F3: borda", view.Page.HelpName);
            StringAssert.Contains("B", view.Page.Defaults);

            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(BorderCell, view.Page.Shortcuts.Listening);
            yield return Tap(_keyboard.tabKey);
            Assert.AreEqual(BorderCell, view.Page.Shortcuts.Listening, "a reservada não serve");
            StringAssert.Contains("Tab", view.Page.Missing);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(view.Shown, "o Esc só desiste da troca");
            Assert.AreEqual(-1, view.Page.Shortcuts.Listening);
            Assert.AreEqual("B", view.Page.Shortcuts.Cells[BorderCell].Key);

            yield return Tap(_keyboard.enterKey);
            yield return Tap(_keyboard.qKey);
            Assert.AreEqual((int)OptionTab.Controls, view.Page.Tab, "a tecla só vai para a ação");
            Assert.AreEqual("Q", view.Page.Shortcuts.Cells[BorderCell].Key);
            Assert.AreEqual("B", view.Page.Shortcuts.Cells[BorderCell + 1].Key);
            Assert.AreEqual("Ver s\u00F3: borda e Refer\u00EAncia trocaram de tecla.", view.Page.Missing);

            yield return Tap(_keyboard.escapeKey);
            yield return null;
            yield return null;
            var hints = Object.FindAnyObjectByType<Glasswright.UI.Bench.BenchHintsView>();
            CollectionAssert.Contains(hints.KeyTexts, "B", "a dica do desenho segue a tecla");
            var input = Object.FindAnyObjectByType<Glasswright.Bench.Table.TablePieceInput>();
            for (var i = 0; i < 300 && !input.isActiveAndEnabled; i++) yield return Tap(_keyboard.enterKey);
            var reference = _boot.Bench.Table.Reference.Pressed;
            yield return Tap(_keyboard.qKey);
            Assert.AreEqual(reference, _boot.Bench.Table.Reference.Pressed);
            Assert.AreEqual(Glasswright.Core.Bench.Table.TableFilter.Border, _boot.Bench.Table.Filter);
            yield return Tap(_keyboard.bKey);
            Assert.AreNotEqual(reference, _boot.Bench.Table.Reference.Pressed);

            Shortcuts.Set(s, Shortcuts.Pause, "p");
            _boot.OpenOptions();
            yield return null;
            yield return Tap(_keyboard.qKey);
            yield return Tap(_keyboard.qKey);
            yield return Tap(_keyboard.downArrowKey);
            for (var i = 0; i < 9; i++) yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual(OptionsMenu.RestoreShortcuts, view.Page.Shortcuts.Focused);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual("B", view.Page.Shortcuts.Cells[BorderCell].Key);
            Assert.AreEqual("Teclas de volta ao padr\u00E3o.", view.Page.Missing);
            Assert.IsEmpty(s.Shortcuts);
        }

        [UnityTest]
        public IEnumerator Bench_ClothKey_MiddleButton_AndMovedPauseKey()
        {
            yield return OpenBench();
            var s = _boot.State;
            var input = Object.FindAnyObjectByType<TablePieceInput>();
            for (var i = 0; i < 300 && !input.isActiveAndEnabled; i++) yield return Tap(_keyboard.enterKey);

            _boot.Bench.Table.Pieces[0].Dirt = new DirtMask(
                Enumerable.Repeat(true, DirtMask.Side * DirtMask.Side).ToArray(), 1, DirtKind.Soot);
            Assert.IsFalse(input.ClothOn);
            yield return Tap(_keyboard.cKey);
            Assert.IsTrue(input.ClothOn, "HTML: pano, C");
            yield return Tap(_keyboard.cKey);
            Assert.IsFalse(input.ClothOn);

            var rig = Object.FindAnyObjectByType<TableCameraRig>();
            var from = rig.Viewport.ToPixel(new double2(960, 540));
            var to = rig.Viewport.ToPixel(new double2(860, 540));
            Set(_mouse.position, new Vector2((float)from.x, (float)from.y));
            yield return null;
            var x = rig.Model.TargetX;
            Press(_mouse.middleButton);
            yield return null;
            Set(_mouse.position, new Vector2((float)to.x, (float)to.y));
            yield return null;
            Release(_mouse.middleButton);
            yield return null;
            Assert.AreEqual(x - 100, rig.Model.TargetX, .5, "o botão do meio leva a mesa junto com o ponteiro");
            x = rig.Model.TargetX;
            Set(_mouse.position, new Vector2((float)from.x, (float)from.y));
            yield return null;
            Assert.AreEqual(x, rig.Model.TargetX, 1e-6, "e solta");

            Shortcuts.Set(s, Shortcuts.Pause, "p");
            Shortcuts.Set(s, Shortcuts.Gather, "backspace");
            _boot.ApplyShortcuts();
            yield return Tap(_keyboard.backspaceKey);
            Assert.IsFalse(_boot.Pause.Shown, "o Backspace agora junta as peças");
            yield return Tap(_keyboard.pKey);
            Assert.IsTrue(_boot.Pause.Shown);
            yield return Tap(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(_boot.Pause.Shown);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(_boot.Pause.Shown, "o Esc sempre pausa");
        }
    }
}
