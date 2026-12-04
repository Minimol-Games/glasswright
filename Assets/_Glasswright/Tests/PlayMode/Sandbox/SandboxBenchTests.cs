using System.Collections;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Table;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D13 · a vista da mesa (Sandbox_Bench, prefab Bench/Table) anda pelo Input System com mouse, teclado e gamepad.
    /// Cada gesto é conferido contra uma <see cref="TableCamera"/> do Core levada pelos mesmos passos.
    /// </summary>
    public sealed class SandboxBenchTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";
        private const double Tolerance = 1e-6;

        private TableCameraRig _rig;
        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            _rig = Object.FindAnyObjectByType<TableCameraRig>();
            Assert.IsNotNull(_rig, "cena sem a mesa");
            yield return null;
        }

        // A câmera de referência começa como a da cena: de casa, centrada, com a mesma inclinação.
        private TableCamera Reference() => Copy(_rig.Model);

        private static TableCamera Copy(TableCamera c)
        {
            var r = new TableCamera { HomeZoom = c.HomeZoom, Tilted = c.Tilted };
            r.Restore(c.TargetZoom, c.TargetX, c.TargetY);
            return r;
        }

        private static void AssertTarget(TableCamera expected, TableCamera actual, string label)
        {
            Assert.AreEqual(expected.TargetZoom, actual.TargetZoom, Tolerance, label + " zoom");
            Assert.AreEqual(expected.TargetX, actual.TargetX, Tolerance, label + " x");
            Assert.AreEqual(expected.TargetY, actual.TargetY, Tolerance, label + " y");
        }

        private Vector2 Pixel(double2 logical)
        {
            var v = _rig.Viewport;
            return new Vector2((float)(v.Rect.x * v.Width + logical.x * v.Scale),
                (float)(v.Rect.y * v.Height + (TableLayout.ScreenHeight - logical.y) * v.Scale));
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Keys_ZoomInAtThePointerAndFitCenters()
        {
            yield return LoadScene();
            var pointer = new double2(1300, 300);
            var pixel = Pixel(pointer);
            Set(_mouse.position, pixel);
            yield return null;
            var expected = Reference();
            var logical = _rig.ToLogical(pixel);

            yield return Tap(_keyboard.equalsKey);
            expected.ZoomAt(logical, TableCamera.KeyZoomStep);
            AssertTarget(expected, _rig.Model, "+");

            yield return Tap(_keyboard.minusKey);
            expected.ZoomAt(logical, 1 / TableCamera.KeyZoomStep);
            AssertTarget(expected, _rig.Model, "−");

            yield return Tap(_keyboard.equalsKey);
            yield return Tap(_keyboard.digit0Key);
            expected.Center(false);
            AssertTarget(expected, _rig.Model, "0");
        }

        [UnityTest]
        public IEnumerator Wheel_ZoomsAtThePointer()
        {
            yield return LoadScene();
            var pixel = Pixel(new double2(600, 800));
            Set(_mouse.position, pixel);
            yield return null;
            var expected = Reference();

            Set(_mouse.scroll, new Vector2(0, 1));
            yield return null;
            Set(_mouse.scroll, Vector2.zero);
            yield return null;
            var units = InputSystem.settings.scrollDeltaBehavior ==
                        InputSettings.ScrollDeltaBehavior.UniformAcrossAllPlatforms ? 1 : 120;
            expected.ZoomAt(_rig.ToLogical(pixel), TableCamera.WheelFactor(-100.0 / units, false, false));
            AssertTarget(expected, _rig.Model, "roda");
        }

        [UnityTest]
        public IEnumerator Drag_PansOnlyPastFourPixels()
        {
            yield return LoadScene();
            Set(_mouse.position, Pixel(new double2(900, 500)));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            var expected = Reference();

            Set(_mouse.position, Pixel(new double2(902, 501)));
            yield return null;
            AssertTarget(expected, _rig.Model, "abaixo do limiar");

            Set(_mouse.position, Pixel(new double2(860, 470)));
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            expected.Pan(new double2(-40, -30));
            AssertTarget(expected, _rig.Model, "arrasto");
        }

        [UnityTest]
        public IEnumerator Gamepad_TriggerZoomsAndStickPans()
        {
            yield return LoadScene();
            var start = Reference();

            Press(_gamepad.rightTrigger);
            yield return null;
            Release(_gamepad.rightTrigger);
            yield return null;
            Assert.Greater(_rig.Model.TargetZoom, start.TargetZoom, "o gatilho aproxima");

            var zoomed = Reference();
            Set(_gamepad.leftStick, new Vector2(1, 0));
            yield return new WaitForSecondsRealtime(.2f);
            Set(_gamepad.leftStick, Vector2.zero);
            yield return null;
            // Analógico para a direita: a vista vai para a direita, a mesa para a esquerda.
            Assert.Less(_rig.Model.TargetX, zoomed.TargetX, "o analógico arrasta a mesa");

            Press(_gamepad.leftStickButton);
            yield return null;
            Release(_gamepad.leftStickButton);
            yield return null;
            zoomed.Center(false);
            AssertTarget(zoomed, _rig.Model, "L3");
        }
    }
}
