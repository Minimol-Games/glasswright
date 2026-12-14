using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.UI.Bench;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D08 · a seleção de peças na cena da mesa: Shift + clique junta peças, pegar uma leva o grupo, a barra da seleção
    /// ("N peças", "Juntar aqui", ✕), Esc solta, Shift + arrastar faz o retângulo, Alt + arrastar o laço (sem arrastar a
    /// mesa), e o gatilho esquerdo do gamepad pinta em vez de afastar.
    /// </summary>
    public sealed class BenchSelectionTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Keyboard _keyboard;
        private Mouse _mouse;
        private Gamepad _gamepad;
        private TableCameraRig _rig;
        private TablePiecesPreview _preview;
        private BenchToolbarView _view;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
        }

        private IEnumerator Load()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            yield return LocalizationSettings.InitializationOperation;
            _preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            _preview.DirtyPieces = 0;
            _preview.Cut = CutKind.Classic;
            yield return null;
            yield return null;
            _rig = Object.FindAnyObjectByType<TableCameraRig>();
            _view = Object.FindAnyObjectByType<BenchToolbarView>();
        }

        // Três peças soltas em pontos conhecidos da tela; as outras saem de vista.
        private TablePiece[] Arrange(params double2[] screen)
        {
            var table = _preview.Table;
            var cam = _rig.Model;
            foreach (var p in table.Pieces.Where(p => !p.Placed)) p.Position = new double2(-4000, -4000);
            var chosen = table.Pieces.Where(p => !p.Placed && !p.Hidden && p.Cluster == null).Take(screen.Length)
                .ToArray();
            for (var i = 0; i < chosen.Length; i++)
            {
                chosen[i].Position = cam.ScreenToWorld(screen[i]);
                table.BringToFront(chosen[i]);
            }
            return chosen;
        }

        private Vector2 Pixel(double2 logical)
        {
            var v = _rig.Viewport;
            return new Vector2((float)(v.Rect.x * v.Width + logical.x * v.Scale),
                (float)(v.Rect.y * v.Height + (TableLayout.ScreenHeight - logical.y) * v.Scale));
        }

        private static Vector2 PanelToPixel(VisualElement e, Vector2 panelPoint)
        {
            var p0 = RuntimePanelUtils.ScreenToPanel(e.panel, Vector2.zero);
            var p1 = RuntimePanelUtils.ScreenToPanel(e.panel, new Vector2(100, 100));
            var scale = (p1 - p0) / 100;
            var screen = new Vector2((panelPoint.x - p0.x) / scale.x, (panelPoint.y - p0.y) / scale.y);
            return new Vector2(screen.x, Screen.height - screen.y);
        }

        private IEnumerator ClickAt(Vector2 pixel)
        {
            Set(_mouse.position, pixel);
            yield return null;
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            yield return null;
        }

        // Arrasta o mouse pelos pontos lógicos, um por quadro.
        private IEnumerator Drag(params double2[] path)
        {
            Set(_mouse.position, Pixel(path[0]));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            foreach (var q in path.Skip(1))
            {
                Set(_mouse.position, Pixel(q));
                yield return null;
            }
            Release(_mouse.leftButton);
            yield return null;
            yield return null;
        }

        private IEnumerator With(ButtonControl key, IEnumerator inner)
        {
            Press(key);
            yield return null;
            yield return inner;
            Release(key);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Mouse_ShiftClickGroupBarEscBoxAndLasso()
        {
            yield return Load();
            var input = Object.FindAnyObjectByType<TablePieceInput>();
            var table = _preview.Table;
            var p = Arrange(new double2(300, 300), new double2(470, 320), new double2(330, 720));
            yield return null;

            // Shift + clique em duas: a barra diz "2 peças".
            yield return With(_keyboard.leftShiftKey, ClickAt(Pixel(new double2(300, 300))));
            yield return With(_keyboard.leftShiftKey, ClickAt(Pixel(new double2(470, 320))));
            CollectionAssert.AreEquivalent(new[] { p[0], p[1] }, input.Selection.Pieces);
            yield return null;
            Assert.AreEqual("2 peças", _view.SelectionText);

            // Pegar uma selecionada leva as duas.
            var before1 = p[1].Position;
            yield return Drag(new double2(300, 300), new double2(340, 330), new double2(380, 360));
            Assert.Greater(math.distance(before1, p[1].Position), 40, "a outra selecionada veio junto");
            Assert.AreEqual(2, input.Selection.Count, "a seleção fica depois de soltar");

            // "Juntar aqui" pela barra.
            var center = input.Selection.Center;
            var gather = _view.Element("tools-sel-gather");
            var picked = gather.panel.Pick(gather.worldBound.center);
            Assert.AreSame(gather, picked, $"o painel pega {picked?.name} em {gather.worldBound}");
            yield return ClickAt(PanelToPixel(gather, gather.worldBound.center));
            table.FinishMotion();
            foreach (var x in new[] { p[0], p[1] })
            {
                Assert.That(x.Position.x, Is.InRange(center.x - 40, center.x + 40));
                Assert.That(x.Position.y, Is.InRange(center.y - 52, center.y + 52));
            }

            // Esc solta a seleção e a barra some.
            Press(_keyboard.escapeKey);
            yield return null;
            Release(_keyboard.escapeKey);
            yield return null;
            Assert.AreEqual(0, input.Selection.Count);
            Assert.IsNull(_view.SelectionText);

            // Shift + arrastar na mesa vazia: o retângulo pega a terceira, e a mesa não anda.
            var x0 = _rig.Model.TargetX;
            yield return With(_keyboard.leftShiftKey,
                Drag(new double2(260, 660), new double2(320, 700), new double2(400, 780)));
            CollectionAssert.AreEqual(new[] { p[2] }, input.Selection.Pieces);
            Assert.AreEqual(x0, _rig.Model.TargetX, 1e-9, "o retângulo não arrasta a mesa");

            // Clique na mesa vazia sem tecla solta a seleção.
            yield return ClickAt(Pixel(new double2(900, 900)));
            Assert.AreEqual(0, input.Selection.Count);

            // Alt + arrastar: o laço em volta das duas primeiras.
            var a = _rig.Model.WorldToScreen(p[0].Position);
            var b = _rig.Model.WorldToScreen(p[1].Position);
            var lo = math.min(a, b) - 60;
            var hi = math.max(a, b) + 60;
            yield return With(_keyboard.leftAltKey, Drag(lo, new double2(hi.x, lo.y), hi, new double2(lo.x, hi.y)));
            CollectionAssert.AreEquivalent(new[] { p[0], p[1] }, input.Selection.Pieces);

            // O ✕ da barra solta.
            yield return null;
            var clear = _view.Element("tools-sel-clear");
            yield return ClickAt(PanelToPixel(clear, clear.worldBound.center));
            Assert.AreEqual(0, input.Selection.Count);
        }

        [UnityTest]
        public IEnumerator Gamepad_LeftTriggerPaintsWithoutZoomingOut()
        {
            yield return Load();
            var input = Object.FindAnyObjectByType<TablePieceInput>();
            var p = Arrange(new double2(600, 300), new double2(700, 700));
            var cursor = Object.FindAnyObjectByType<TableGamepadCursor>();
            cursor.Model.Show();
            cursor.Model.Position = new double2(600, 300);
            yield return null;
            var zoom = _rig.Model.TargetZoom;

            Set(_gamepad.leftTrigger, 1f);
            yield return null;
            cursor.Model.Position = new double2(700, 700);
            yield return null;
            yield return null;
            Set(_gamepad.leftTrigger, 0f);
            yield return null;
            CollectionAssert.AreEquivalent(p, input.Selection.Pieces);
            Assert.AreEqual(zoom, _rig.Model.TargetZoom, 1e-9, "na mesa o gatilho esquerdo não afasta");

            // B solta a seleção.
            Press(_gamepad.buttonEast);
            yield return null;
            Release(_gamepad.buttonEast);
            yield return null;
            Assert.AreEqual(0, input.Selection.Count);
        }
    }
}
