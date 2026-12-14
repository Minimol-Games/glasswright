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
    /// D08 · os montes na cena da mesa (HTML: dr e A6): N guarda a seleção num monte novo e mostra o trilho; o clique
    /// abre o monte; a peça puxada da grade vai à mesa e, solta na grade, volta ao monte; o menu desfaz o monte; T
    /// esconde o trilho; no gamepad, Y mostra e o A sobre o monte o abre.
    /// </summary>
    public sealed class BenchPilesTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Keyboard _keyboard;
        private Mouse _mouse;
        private Gamepad _gamepad;
        private TableCameraRig _rig;
        private TablePiecesPreview _preview;
        private TablePieceInput _input;
        private BenchPilesView _view;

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
            _preview.ToolLevel = 2;
            _preview.Cut = CutKind.Classic;
            yield return null;
            yield return null;
            _rig = Object.FindAnyObjectByType<TableCameraRig>();
            _input = Object.FindAnyObjectByType<TablePieceInput>();
            _view = Object.FindAnyObjectByType<BenchPilesView>();
            Assert.IsNotNull(_view, "cena sem o trilho de montes");
        }

        // Peças soltas em pontos conhecidos da tela; as outras saem de vista.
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

        private static Vector2 Center(VisualElement e)
        {
            var c = e.worldBound.center;
            var p0 = RuntimePanelUtils.ScreenToPanel(e.panel, Vector2.zero);
            var p1 = RuntimePanelUtils.ScreenToPanel(e.panel, new Vector2(100, 100));
            var scale = (p1 - p0) / 100;
            var screen = new Vector2((c.x - p0.x) / scale.x, (c.y - p0.y) / scale.y);
            return new Vector2(screen.x, Screen.height - screen.y);
        }

        private IEnumerator ClickAt(Vector2 pixel, ButtonControl button = null)
        {
            button ??= _mouse.leftButton;
            Set(_mouse.position, pixel);
            yield return null;
            yield return null;
            Press(button);
            yield return null;
            Release(button);
            yield return null;
            yield return null;
        }

        // Aperta em um pixel, anda pelos outros, um por quadro, e solta.
        private IEnumerator DragPixels(params Vector2[] path)
        {
            Set(_mouse.position, path[0]);
            yield return null;
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            foreach (var q in path.Skip(1))
            {
                Set(_mouse.position, q);
                yield return null;
            }
            Release(_mouse.leftButton);
            yield return null;
            yield return null;
        }

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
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
        public IEnumerator Mouse_NewOpenTakeOutPutBackAndBreakUp()
        {
            yield return Load();
            var table = _preview.Table;
            var p = Arrange(new double2(300, 300), new double2(470, 320), new double2(330, 720));
            yield return null;
            Assert.IsFalse(_view.Visible, "sem peças guardadas o trilho começa fechado");

            // Shift + clique em duas e N: um monte com as duas, o trilho aparece e o botão Montes fica apertado.
            yield return With(_keyboard.leftShiftKey, ClickAt(Pixel(new double2(300, 300))));
            yield return With(_keyboard.leftShiftKey, ClickAt(Pixel(new double2(470, 320))));
            yield return Tap(_keyboard.nKey);
            Assert.AreEqual(1, table.Piles.All.Count);
            var pile = table.Piles.All[0];
            CollectionAssert.AreEquivalent(new[] { p[0], p[1] }, table.Piles.PiecesIn(pile));
            Assert.AreEqual(0, _input.Selection.Count, "a seleção perde as guardadas");
            Assert.IsTrue(_view.Visible);
            var bar = Object.FindAnyObjectByType<BenchToolbarView>();
            Assert.IsTrue(bar.Element("tools-piles").ClassListContains("t06-ferr__botao--apertado"));
            var row = _view.Element($"pile-{pile.Id}");
            // HTML: lr, o nome vem da base: as duas primeiras do corte são da borda.
            Assert.AreEqual(PileBaseKind.Border, pile.Base.Kind);
            Assert.AreEqual("Bordas", row.Q<Label>(className: "t06-trilho__nome").text);
            Assert.AreEqual("2", row.Q<Label>(className: "t06-trilho__n").text);
            Assert.AreEqual("2 guardadas", ((Label)_view.Element("piles-total")).text);

            // Um clique abre o monte depois da espera do clique duplo: a grade com as duas peças.
            yield return ClickAt(Center(row));
            yield return new WaitForSecondsRealtime(.4f);
            yield return null;
            Assert.AreEqual(pile.Id, _view.OpenPile);
            Assert.AreEqual("2 peças", ((Label)_view.Element("piles-open-count")).text);
            var cell = _view.Element("pile-cell-0");
            Assert.IsNotNull(cell);
            var taken = table.Piles.PiecesIn(pile)[0];

            // Puxar a peça da grade para a mesa: sai do monte e cai onde soltou.
            var drop = new double2(700, 500);
            yield return DragPixels(Center(cell), Center(cell) + new Vector2(-60, 0), Pixel(new double2(900, 500)),
                Pixel(drop));
            Assert.IsNull(taken.Pile, "a peça saiu do monte");
            Assert.IsNull(table.Held);
            Assert.Less(math.distance(_rig.Model.WorldToScreen(taken.Position), drop), 30);
            Assert.AreEqual(1, table.Piles.PiecesIn(pile).Count);

            // Soltar a peça na grade do monte aberto a guarda de novo.
            yield return null;
            var grid = _view.Element("piles-grid");
            yield return DragPixels(Pixel(drop), Pixel(drop + new double2(200, 0)), Center(grid));
            Assert.AreSame(pile, taken.Pile, "solta na grade, volta ao monte");
            Assert.AreEqual(2, table.Piles.PiecesIn(pile).Count);

            // "Devolver tudo": as peças voltam à mesa, o monte fica vazio.
            yield return null;
            yield return ClickAt(Center(_view.Element("piles-return")));
            Assert.AreEqual(0, table.Piles.PiecesIn(pile).Count);
            Assert.IsTrue(p[0].Pile == null && p[1].Pile == null);
            Assert.AreEqual(1, table.Piles.All.Count, "o monte fica");

            // O menu (⋯): "Desfazer o monte" o tira do trilho e volta à lista.
            yield return ClickAt(Center(_view.Element("piles-menu")));
            Assert.IsTrue(_view.Busy, "o menu abriu");
            var delete = _view.Element("piles-menu-panel").Query<Button>().ToList()
                .First(b => b.text == "Desfazer o monte");
            yield return ClickAt(Center(delete));
            Assert.AreEqual(0, table.Piles.All.Count);
            Assert.IsNull(_view.OpenPile);
            Assert.IsFalse(_view.Busy);

            // T esconde o trilho.
            yield return Tap(_keyboard.tKey);
            Assert.IsFalse(_view.Visible);
        }

        [UnityTest]
        public IEnumerator Mouse_DropOnNewPileAndMergeRows()
        {
            yield return Load();
            var table = _preview.Table;
            var p = Arrange(new double2(300, 300), new double2(470, 320));
            yield return Tap(_keyboard.tKey);
            Assert.IsTrue(_view.Visible, "T mostra o trilho");

            // Arrastar uma peça sobre "+ Novo monte" cria o monte com ela.
            var newButton = _view.Element("piles-new");
            yield return DragPixels(Pixel(new double2(300, 300)), Pixel(new double2(800, 400)), Center(newButton));
            Assert.AreEqual(1, table.Piles.All.Count);
            Assert.AreSame(table.Piles.All[0], p[0].Pile);

            // A outra, num monte novo pelo botão do trilho com ela selecionada.
            yield return With(_keyboard.leftShiftKey, ClickAt(Pixel(new double2(470, 320))));
            yield return null;
            yield return ClickAt(Center(_view.Element("piles-new")));
            Assert.AreEqual(2, table.Piles.All.Count);
            var second = table.Piles.All[1];
            Assert.AreSame(second, p[1].Pile);

            // Arrastar a linha do segundo sobre a do primeiro junta os dois.
            yield return null;
            var from = _view.Element($"pile-{second.Id}");
            var into = _view.Element($"pile-{table.Piles.All[0].Id}");
            yield return DragPixels(Center(from), Center(from) + new Vector2(0, 20), Center(into));
            Assert.AreEqual(1, table.Piles.All.Count);
            Assert.AreEqual(2, table.Piles.PiecesIn(table.Piles.All[0]).Count);
        }

        [UnityTest]
        public IEnumerator Gamepad_YShowsAndAOpensThePile()
        {
            yield return Load();
            var table = _preview.Table;
            var p = Arrange(new double2(600, 300));
            table.Piles.Create(new[] { p[0] });
            yield return null;
            yield return Tap(_gamepad.buttonNorth);
            Assert.IsTrue(_view.Visible, "Y mostra o trilho");

            var cursor = Object.FindAnyObjectByType<TableGamepadCursor>();
            cursor.Model.Show();
            var row = _view.Element($"pile-{table.Piles.All[0].Id}");
            cursor.Model.Position = _rig.ToLogical(Center(row));
            yield return null;
            yield return null;
            yield return Tap(_gamepad.buttonSouth);
            Assert.AreEqual(table.Piles.All[0].Id, _view.OpenPile, "o A sobre o monte o abre");

            yield return Tap(_gamepad.buttonNorth);
            Assert.IsFalse(_view.Visible, "Y esconde");
        }
    }
}
