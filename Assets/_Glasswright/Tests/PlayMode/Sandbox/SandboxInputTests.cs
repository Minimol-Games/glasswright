using System.Collections;
using System.Linq;
using Glasswright.App.Sandbox;
using Glasswright.Framework.Picking;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// Checkpoint da Fase 2: a cena de teste anda por mouse, teclado e controle, nas 3 línguas.
    /// A04 (dono do clique), A05 (avanço de leitura), A06 (foco por setas, parcial) e A08 (input), com o input simulado.
    /// </summary>
    public sealed class SandboxInputTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Input.unity";

        private SandboxBootstrap _boot;
        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private Mouse _mouse;

#if UNITY_EDITOR
        private uint _savedWidth;
        private uint _savedHeight;
#endif

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            _mouse = InputSystem.AddDevice<Mouse>();
#if UNITY_EDITOR
            // O foco pelas setas usa coordenadas normalizadas da tela (HTML: Z2), então o caminho entre as estações
            // depende da proporção. Fixa a Game view na resolução de referência (1920 × 1080, CONVENCOES §3): sem
            // isso, num Editor com a Game view numa faixa de 4:1, a seta para a direita pula a foto.
            UnityEditor.PlayModeWindow.GetRenderingResolution(out _savedWidth, out _savedHeight);
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "SandboxInputTests");
#endif
        }

        public override void TearDown()
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(_savedWidth, _savedHeight, "SandboxInputTests");
#endif
            base.TearDown();
        }

        private IEnumerator LoadScene(string locale = "pt-BR")
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(locale);
            _boot = Object.FindAnyObjectByType<SandboxBootstrap>();
            Assert.IsNotNull(_boot, "cena de teste sem o bootstrap");
            yield return null;
        }

        private static IEnumerator Until(System.Func<bool> condition, float seconds = 3f)
        {
            var end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        private static IEnumerator Wait(float seconds) => new WaitForSecondsRealtime(seconds);

        private Hotspot Station(string name) => _boot.Hotspots.First(h => h.transform.parent.name == name);

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Keyboard_ArrowsFocusAndEnterReadsUntilClosed()
        {
            yield return LoadScene();
            Assert.IsNull(_boot.Input.Focused);

            yield return Tap(_keyboard.rightArrowKey);
            Assert.IsNotNull(_boot.Input.Focused, "a 1ª seta foca alguém");

            var target = Station("Station_Photo");
            for (var i = 0; i < 6 && _boot.Input.Focused != target; i++) yield return Tap(_keyboard.rightArrowKey);
            Assert.AreSame(target, _boot.Input.Focused);
            yield return Until(() => _boot.Captions.CurrentVerb == "Olhar a foto");
            Assert.AreEqual("Olhar a foto", _boot.Captions.CurrentVerb);

            yield return Tap(_keyboard.enterKey);
            Assert.IsNotNull(_boot.Reading.Active, "Enter ativa o foco");
            yield return Until(() => !string.IsNullOrEmpty(_boot.Captions.CurrentText));
            Assert.AreEqual("Na foto de 1889, falta um azul na vitrine. Do tamanho deste.", _boot.Captions.CurrentText);

            // A05: nada some por tempo; a dica aparece depois de 1,5 s, com a palavra do teclado.
            yield return Wait(1.7f);
            Assert.IsNotNull(_boot.Reading.Active);
            StringAssert.StartsWith("Enter para continuar", _boot.Captions.CurrentHint);

            yield return Tap(_keyboard.enterKey);
            Assert.IsNull(_boot.Reading.Active, "o 2º Enter fecha");
            Assert.IsNull(_boot.Owner.Top);
        }

        [UnityTest]
        public IEnumerator Keyboard_ArrowsAreBlockedWhileADialogueIsOpen()
        {
            yield return LoadScene();
            var focused = Station("Station_Photo");
            for (var i = 0; i < 6 && _boot.Input.Focused != focused; i++) yield return Tap(_keyboard.rightArrowKey);
            Assert.AreSame(focused, _boot.Input.Focused);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(Glasswright.Framework.Input.InputLayer.Dialogue, _boot.Owner.Top);

            yield return Tap(_keyboard.rightArrowKey);
            yield return Tap(_keyboard.leftArrowKey);

            Assert.AreSame(focused, _boot.Input.Focused);
        }

        [UnityTest]
        public IEnumerator Gamepad_DpadFocusesAndAReadsWithTheGamepadHint()
        {
            yield return LoadScene();
            yield return Tap(_gamepad.dpad.right);
            Assert.IsNotNull(_boot.Input.Focused);
            var cat = Station("Station_Cat");
            for (var i = 0; i < 6 && _boot.Input.Focused != cat; i++) yield return Tap(_gamepad.dpad.right);
            Assert.AreSame(cat, _boot.Input.Focused);

            yield return Tap(_gamepad.buttonSouth);
            yield return Wait(1.7f);
            StringAssert.StartsWith("A para continuar", _boot.Captions.CurrentHint);

            yield return Tap(_gamepad.buttonSouth);
            Assert.IsNull(_boot.Reading.Active);
        }

        [UnityTest]
        public IEnumerator Mouse_HoverFocusesAndClickOpensThenClickAdvances()
        {
            yield return LoadScene();
            var cat = Station("Station_Cat");
            var screen = Camera.main.WorldToScreenPoint(cat.GetComponent<Collider>().bounds.center);

            Set(_mouse.position, new Vector2(screen.x, screen.y));
            yield return null;
            yield return null;
            Assert.AreSame(cat, _boot.Input.Focused, "o mouse em cima dá o foco");

            yield return Tap(_mouse.leftButton);
            Assert.IsNotNull(_boot.Reading.Active);
            yield return Until(() => !string.IsNullOrEmpty(_boot.Captions.CurrentText));
            Assert.AreEqual("Olha a minha mesa, toda colorida! E o gato não sai mais daquele quadrado de luz.",
                _boot.Captions.CurrentText);

            yield return Wait(0.4f);
            yield return Tap(_mouse.leftButton);
            Assert.IsNull(_boot.Reading.Active, "o clique na fala avança e não reabre o hotspot");
        }

        [UnityTest]
        public IEnumerator Mouse_DragIsNotAClick()
        {
            yield return LoadScene();
            var cat = Station("Station_Cat");
            var screen = (Vector2)Camera.main.WorldToScreenPoint(cat.GetComponent<Collider>().bounds.center);
            Set(_mouse.position, screen);
            yield return null;

            Press(_mouse.leftButton);
            yield return null;
            Set(_mouse.position, screen + new Vector2(30, 0));
            yield return null;
            Release(_mouse.leftButton);
            yield return null;

            Assert.IsNull(_boot.Reading.Active);
        }

        [UnityTest]
        public IEnumerator Caption_IsNotModal_ClickClosesItAndReachesTheScene()
        {
            yield return LoadScene();
            Station("Station_Calendar").Activate();
            Assert.IsNotNull(_boot.Reading.Active);
            Assert.IsNull(_boot.Owner.Top, "legenda não é camada");

            var cat = Station("Station_Cat");
            var screen = Camera.main.WorldToScreenPoint(cat.GetComponent<Collider>().bounds.center);
            Set(_mouse.position, new Vector2(screen.x, screen.y));
            yield return null;
            yield return Wait(0.4f);
            yield return Tap(_mouse.leftButton);

            yield return Until(() => _boot.Captions.CurrentText ==
                "Olha a minha mesa, toda colorida! E o gato não sai mais daquele quadrado de luz.");
            Assert.AreSame(cat.Text, _boot.Reading.Active?.Body, "a legenda fechou e o clique abriu o gato");
        }

        [UnityTest]
        public IEnumerator Language_LCyclesPtEnEs_AndTextsFollow()
        {
            yield return LoadScene();
            yield return Tap(_keyboard.rightArrowKey);
            var cat = Station("Station_Cat");
            for (var i = 0; i < 6 && _boot.Input.Focused != cat; i++) yield return Tap(_keyboard.rightArrowKey);
            yield return Until(() => _boot.Captions.CurrentVerb == "Olhar o gato");

            var seen = new[] { "Olhar o gato" }.ToList();
            for (var i = 0; i < 2; i++)
            {
                var before = LocalizationSettings.SelectedLocale;
                yield return Tap(_keyboard.lKey);
                yield return Until(() => LocalizationSettings.SelectedLocale != before && _boot.Captions.CurrentVerb != seen.Last());
                seen.Add(_boot.Captions.CurrentVerb);
            }

            CollectionAssert.AreEquivalent(new[] { "Olhar o gato", "Look at the cat", "Mirar al gato" }, seen);
        }
    }
}
