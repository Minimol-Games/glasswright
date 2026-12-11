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
    /// D08 · os tapetes de feltro na cena da mesa (HTML: J1, _desenharTapetes, c2 e I2): "Estender num tapete" põe as
    /// peças guardadas na mesa, no tapete desenhado por baixo das soltas; a aba arrastada leva o tapete e as peças; o
    /// clique na aba abre o menu do tapete (arrumar, recolher, guardar, abrir no trilho, tirar); no gamepad, o A na aba
    /// abre o mesmo menu.
    /// </summary>
    public sealed class BenchMatsTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Keyboard _keyboard;
        private Mouse _mouse;
        private Gamepad _gamepad;
        private TableCameraRig _rig;
        private TablePiecesPreview _preview;
        private TablePieceInput _input;
        private BenchPilesView _piles;
        private BenchMatsView _mats;
        private TableSurface _surface;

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
            _piles = Object.FindAnyObjectByType<BenchPilesView>();
            _mats = Object.FindAnyObjectByType<BenchMatsView>();
            _surface = Object.FindAnyObjectByType<TableSurface>();
            Assert.IsNotNull(_mats, "cena sem os tapetes");
        }

        // Um monte com três peças guardadas, e as outras soltas fora de vista.
        private TablePile PileOfThree()
        {
            var table = _preview.Table;
            foreach (var p in table.Pieces.Where(p => !p.Placed)) p.Position = new double2(-4000, -4000);
            var chosen = table.Pieces.Where(p => !p.Placed && !p.Hidden && p.Cluster == null).Take(3).ToArray();
            return table.Piles.Create(chosen);
        }

        private Vector2 Pixel(double2 logical)
        {
            var v = _rig.Viewport;
            return new Vector2((float)(v.Rect.x * v.Width + logical.x * v.Scale),
                (float)(v.Rect.y * v.Height + (TableLayout.ScreenHeight - logical.y) * v.Scale));
        }

        // O centro da aba do tapete, em px lógicos da tela.
        private double2 HandleCenter(TablePile pile)
        {
            var cam = _rig.Model;
            var h = _preview.Table.Piles.Handle(pile, cam.Zoom);
            return cam.WorldToScreen(h.xy + h.zw / 2);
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

        private Button MenuItem(string text) =>
            _piles.Element("piles-menu-panel").Query<Button>().ToList().First(b => b.text == text);

        [UnityTest]
        public IEnumerator Mouse_ExtendDragTidyAndStoreTheMat()
        {
            yield return Load();
            var table = _preview.Table;
            var pile = PileOfThree();
            yield return Tap(_keyboard.tKey);
            var row = _piles.Element($"pile-{pile.Id}");
            var name = row.Q<Label>(className: "t06-trilho__nome").text;

            // Abrir o monte e "Estender num tapete": as três vão para a mesa, no tapete.
            yield return ClickAt(Center(row));
            yield return new WaitForSecondsRealtime(.4f);
            yield return null;
            Assert.AreEqual(pile.Id, _piles.OpenPile);
            var extend = (Button)_piles.Element("piles-mat");
            Assert.AreEqual("Estender num tapete", extend.text);
            yield return ClickAt(Center(extend));
            yield return null;
            Assert.IsNotNull(pile.Mat, "o monte ganhou um tapete");
            Assert.AreEqual(3, table.Piles.PiecesOnMat(pile).Count);
            Assert.AreEqual(0, table.Piles.PiecesIn(pile).Count);
            Assert.IsTrue(table.Piles.MatVisible(pile, _rig.Model), "o tapete está à vista");

            // A camada dos tapetes chega à mesa, com o nome do monte na aba; o trilho mostra "3 no tapete".
            Assert.IsNotNull(_mats.Layer);
            Assert.AreSame(_mats.Layer, _surface.Mats);
            Assert.AreEqual(name, _mats.NameOn(pile.Id));
            Assert.AreEqual("3 no tapete", ((Label)_piles.Element("piles-open-mat")).text);
            Assert.IsFalse(_piles.Element("piles-mat-actions").ClassListContains("gw-escondido"));
            Assert.AreEqual(
                "As peças deste monte estão no tapete, na mesa. Arraste uma para cá para guardar de novo.",
                ((Label)_piles.Element("piles-grid-empty")).text);

            // O ponteiro na aba a acende.
            var handle = HandleCenter(pile);
            Set(_mouse.position, Pixel(handle));
            yield return null;
            yield return null;
            Assert.AreEqual(pile.Id, _input.HoverHandle);

            // Arrastar a aba leva o tapete e as peças junto.
            var before = pile.Mat.Value;
            var piece = table.Piles.PiecesOnMat(pile)[0];
            var offset = piece.Position - before.xy;
            // Para baixo: à esquerda ficam a barra de ferramentas e o Estojo, que ficam com o ponteiro.
            yield return DragPixels(Pixel(handle), Pixel(handle + new double2(0, 30)),
                Pixel(handle + new double2(10, 180)));
            var after = pile.Mat.Value;
            Assert.Greater(after.y - before.y, 80 / _rig.Model.Zoom, "o tapete andou para baixo");
            Assert.Less(math.distance(piece.Position - after.xy, offset), 1, "a peça andou com o tapete");
            Assert.IsFalse(_piles.Busy, "arrastar não abre o menu");

            // O clique na aba abre o menu do tapete; "Arrumar" põe as peças em grade.
            var hc = HandleCenter(pile);
            Assert.IsFalse(_input.OverInterface(hc), "a aba fica fora da barra e do trilho");
            yield return ClickAt(Pixel(hc));
            Assert.IsTrue(_piles.Busy, "o menu do tapete abriu");
            Assert.AreEqual("3 no tapete",
                _piles.Element("piles-menu-panel").Q<Label>(className: "t06-menu-monte__sub").text);
            yield return ClickAt(Center(MenuItem("Arrumar")));
            Assert.IsFalse(_piles.Busy);
            Assert.AreEqual(3, table.Piles.PiecesOnMat(pile).Count);

            // "Guardar no trilho": as peças voltam ao monte e o tapete some.
            yield return ClickAt(Pixel(HandleCenter(pile)));
            yield return ClickAt(Center(MenuItem("Guardar no trilho")));
            Assert.IsNull(pile.Mat);
            Assert.AreEqual(3, table.Piles.PiecesIn(pile).Count);
            yield return null;
            Assert.IsNull(_mats.Layer, "sem tapetes, a camada sai");
        }

        [UnityTest]
        public IEnumerator Gamepad_AOnTheHandleOpensTheMatMenu_AndRemoveLeavesThePieces()
        {
            yield return Load();
            var table = _preview.Table;
            var pile = PileOfThree();
            table.Piles.ExtendMat(pile, _rig.Model);
            yield return null;
            yield return null;
            var cursor = Object.FindAnyObjectByType<TableGamepadCursor>();
            cursor.Model.Show();
            cursor.Model.Position = HandleCenter(pile);
            yield return null;
            cursor.Model.Position = HandleCenter(pile);
            yield return Tap(_gamepad.buttonSouth);
            Assert.IsTrue(_piles.Busy, "o A na aba abre o menu do tapete");

            yield return ClickAt(Center(MenuItem("Tirar o tapete")));
            Assert.IsNull(pile.Mat);
            Assert.AreEqual(0, table.Piles.PiecesIn(pile).Count, "as peças ficam na mesa");
            Assert.AreEqual(0, table.Piles.All.Count, "o monte sem peças sai do trilho");
        }
    }
}
