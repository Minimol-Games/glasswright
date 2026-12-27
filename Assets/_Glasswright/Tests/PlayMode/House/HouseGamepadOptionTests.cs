using System.Collections;
using Glasswright.App.House;
using Glasswright.Bench.Table;
using Glasswright.Core.House;
using Glasswright.Core.Options;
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
    /// H, A08 · com o controle desligado nas Opções, nada no jogo ouve o gamepad, nem o que chega depois; ligado de novo,
    /// ele volta (HTML: controles.controle, Ft).
    /// </summary>
    public sealed class HouseGamepadOptionTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Gamepad _pad;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _pad = InputSystem.AddDevice<Gamepad>();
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
        public IEnumerator Gamepad_TurnedOff_IsIgnored_UntilTurnedOnAgain()
        {
            yield return OpenBench();
            var s = _boot.State;
            var input = Object.FindAnyObjectByType<TablePieceInput>();
            var cursor = Object.FindAnyObjectByType<TableGamepadCursor>();
            // O cartão de ferramenta nova (E08) pode abrir junto com a mesa e segura o input até fechar.
            for (var i = 0; i < 300 && !cursor.Visible; i++)
            {
                if (!input.isActiveAndEnabled) yield return Tap(_pad.buttonSouth);
                Set(_pad.leftStick, Vector2.right);
                yield return null;
                yield return null;
                Set(_pad.leftStick, Vector2.zero);
                yield return null;
            }
            Assert.IsTrue(cursor.Visible, $"modelo {cursor.Model.Visible}, ativo {cursor.isActiveAndEnabled}, " +
                                          $"suspenso {cursor.Suspended}, atual {Gamepad.current?.enabled}");

            s.Options[OptionsCatalog.Gamepad] = "desligado";
            yield return null;
            yield return null;
            Assert.IsFalse(_pad.enabled);
            Assert.IsFalse(cursor.Visible, "o cursor dourado some");
            yield return Tap(_pad.startButton);
            Assert.IsFalse(_boot.Pause.Shown);
            var late = InputSystem.AddDevice<Gamepad>();
            yield return null;
            yield return null;
            Assert.IsFalse(late.enabled, "o que chega depois também não vale");

            s.Options[OptionsCatalog.Gamepad] = "ligado";
            yield return null;
            yield return null;
            Assert.IsTrue(_pad.enabled && late.enabled);
            yield return Tap(_pad.startButton);
            Assert.IsTrue(_boot.Pause.Shown);
        }
    }
}
