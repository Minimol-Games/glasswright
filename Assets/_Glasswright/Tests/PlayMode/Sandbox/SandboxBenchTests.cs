using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cutting;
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
    /// D13 · a vista da mesa (Sandbox_Bench, prefab Bench/Table) anda pelo Input System com mouse, teclado e gamepad.
    /// Cada gesto é conferido contra uma <see cref="TableCamera"/> do Core levada pelos mesmos passos.
    /// D04 · o mouse e o cursor do gamepad pegam, arrastam, encaixam, giram e viram as peças da
    /// <see cref="BenchTable"/> da prévia.
    /// D06 · a mesa completa passa a soldar, e o mouse e o cursor do gamepad seguram o ferro nas juntas.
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
            // O mouse guarda a posição em float: o ponto lógico que o rig lê de volta pode sair a ~1e-5 do pedido
            // quando a escala da tela não é inteira, então o esperado passa pela mesma ida e volta.
            expected.Pan(_rig.ToLogical(Pixel(new double2(860, 470))) - _rig.ToLogical(Pixel(new double2(900, 500))));
            AssertTarget(expected, _rig.Model, "arrasto");
        }

        [UnityTest]
        public IEnumerator Gamepad_TriggerZoomsAtTheCursorAndStickMovesIt()
        {
            yield return LoadScene();
            var cursor = Object.FindAnyObjectByType<TableGamepadCursor>();
            cursor.Model.Position = new double2(1300, 300);
            yield return null;
            var expected = Reference();

            Press(_gamepad.rightTrigger);
            yield return null;
            Release(_gamepad.rightTrigger);
            yield return null;
            expected.ZoomAt(new double2(1300, 300), TableCamera.WheelFactor(-TablePad.ZoomNotch, false, false));
            AssertTarget(expected, _rig.Model, "gatilho no cursor");

            Set(_gamepad.leftStick, new Vector2(1, 0));
            yield return new WaitForSecondsRealtime(.2f);
            Set(_gamepad.leftStick, Vector2.zero);
            yield return null;
            Assert.Greater(cursor.Position.x, 1300, "o analógico leva o cursor");
            Assert.IsTrue(cursor.Visible);
            AssertTarget(expected, _rig.Model, "o analógico não arrasta a mesa");

            Press(_gamepad.leftStickButton);
            yield return null;
            Release(_gamepad.leftStickButton);
            yield return null;
            expected.Center(false);
            AssertTarget(expected, _rig.Model, "L3");
        }

        [UnityTest]
        public IEnumerator Gamepad_AOnTheEmptyTable_PansWithTheCursor()
        {
            yield return LoadScene();
            var cursor = Object.FindAnyObjectByType<TableGamepadCursor>();
            cursor.Model.Position = new double2(900, 500);
            yield return null;
            var expected = Reference();
            Press(_gamepad.buttonSouth);
            yield return null;
            cursor.Model.Position = new double2(860, 470);
            yield return null;
            Release(_gamepad.buttonSouth);
            yield return null;
            expected.Pan(new double2(-40, -30));
            AssertTarget(expected, _rig.Model, "arrasto com A");
        }

        /// <summary>Uma peça solta de frente e sem giro que o ponteiro pega no centro dela.</summary>
        private static TablePiece UprightUnderItsCenter(BenchTable table, TableCamera cam)
        {
            foreach (var p in table.Pieces)
                if (!p.Placed && p.Rotation == 0 && !p.Back && table.CanPlace(p) && table.PieceNear(p.Position, cam.Zoom) == p)
                    return p;
            Assert.Fail("nenhuma peça de frente e sem giro");
            return null;
        }

        [UnityTest]
        public IEnumerator Mouse_DragPieceOntoItsPlace_SnapsWithoutPanning()
        {
            yield return LoadScene();
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            var surface = Object.FindAnyObjectByType<TableSurface>();
            var table = preview.Table;
            Assert.IsNotNull(table, "a prévia não abriu a mesa");
            var cam = _rig.Model;
            var piece = UprightUnderItsCenter(table, cam);
            var pixel = Pixel(cam.WorldToScreen(piece.Position));
            Set(_mouse.position, pixel);
            yield return null;
            var expected = Reference();
            var grabbed = cam.ScreenToWorld(_rig.ToLogical(pixel));
            var offset = piece.Position - grabbed;

            Press(_mouse.leftButton);
            yield return null;
            Assert.AreSame(piece, table.Held, "pegou a peça");

            Set(_mouse.position, Pixel(cam.WorldToScreen(piece.Target - offset + new double2(3, -2))));
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            Assert.IsNull(table.Held);
            Assert.IsTrue(piece.Placed, "encaixou");
            CollectionAssert.Contains(surface.Placed, piece.Shape.SourceIndex);
            AssertTarget(expected, _rig.Model, "a mesa não se mexe ao arrastar a peça");
        }

        [UnityTest]
        public IEnumerator Mouse_RightClickAndR_RotateThePieceUnderThePointer()
        {
            yield return LoadScene();
            var table = Object.FindAnyObjectByType<TablePiecesPreview>().Table;
            var cam = _rig.Model;
            var piece = UprightUnderItsCenter(table, cam);
            var hit = table.PieceAt(piece.Position);
            Assume.That(hit, Is.SameAs(piece), "o centro cai dentro da peça");
            Set(_mouse.position, Pixel(cam.WorldToScreen(piece.Position)));
            yield return null;

            yield return Tap(_mouse.rightButton);
            Assert.AreEqual(1, piece.Rotation, "botão direito");
            yield return Tap(_keyboard.rKey);
            Assert.AreEqual(2, piece.Rotation, "R");
        }
        [UnityTest]
        public IEnumerator Gamepad_ACarriesThePieceToItsPlace_AndShouldersAndXTurnIt()
        {
            yield return LoadScene();
            var table = Object.FindAnyObjectByType<TablePiecesPreview>().Table;
            var cursor = Object.FindAnyObjectByType<TableGamepadCursor>();
            var cam = _rig.Model;
            var piece = UprightUnderItsCenter(table, cam);
            Assume.That(table.PieceAt(piece.Position), Is.SameAs(piece), "o centro cai dentro da peça");

            cursor.Model.Position = cam.WorldToScreen(piece.Position);
            yield return null;
            yield return Tap(_gamepad.rightShoulder);
            Assert.AreEqual(1, piece.Rotation, "RB");
            yield return Tap(_gamepad.leftShoulder);
            Assert.AreEqual(2, piece.Rotation, "LB");
            yield return Tap(_gamepad.buttonWest);
            Assert.IsTrue(piece.Back, "X vira");
            yield return Tap(_gamepad.buttonWest);
            yield return Tap(_gamepad.rightShoulder);
            yield return Tap(_gamepad.rightShoulder);
            Assert.AreEqual(0, piece.Rotation);
            Assert.IsFalse(piece.Back);

            var expected = Reference();
            cursor.Model.Position = cam.WorldToScreen(piece.Position);
            Press(_gamepad.buttonSouth);
            yield return null;
            Assert.AreSame(piece, table.Held, "A pega a peça no cursor");
            cursor.Model.Position = cam.WorldToScreen(piece.Target + new double2(3, -2));
            yield return null;
            Release(_gamepad.buttonSouth);
            yield return null;
            Assert.IsTrue(piece.Placed, "encaixou");
            AssertTarget(expected, _rig.Model, "a mesa não se mexe");
        }
        [UnityTest]
        public IEnumerator Preview_RadialCut_PlacesRingByRingWithTheMouse()
        {
            // HTML: t5 leva o tamanho pedido (48) ao primeiro do radial na escala real (60); podeEncaixar só aceita a
            // peça de um anel depois do anterior inteiro.
            yield return LoadScene();
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            var surface = Object.FindAnyObjectByType<TableSurface>();
            preview.Cut = CutKind.Radial;
            yield return null;
            var table = preview.Table;
            Assert.AreEqual(CutKind.Radial, table.Kind);
            Assert.AreEqual(61, table.Pieces.Count, "o radial de 60 do V04 sai com 61 peças, como no HTML (cuts/radial)");
            Assert.AreEqual(0, table.ActiveRing);
            var outer = table.Pieces.First(p => p.Shape.Ring > 0);
            Assert.IsFalse(table.CanPlace(outer), "anel de fora antes do centro");

            var cam = _rig.Model;
            // Uma peça do centro, endireitada e posta por cima das outras para o ponteiro pegá-la.
            var piece = table.Pieces.First(p => p.Shape.Ring == 0 && !p.Placed);
            Assert.IsTrue(table.CanPlace(piece), "o anel do centro encaixa");
            while (piece.Rotation != 0) table.Rotate(piece);
            if (piece.Back) table.Flip(piece);
            table.BringToFront(piece);
            table.FinishMotion();
            Assume.That(table.PieceNear(piece.Position, cam.Zoom), Is.SameAs(piece), "o centro cai dentro da peça");
            Set(_mouse.position, Pixel(cam.WorldToScreen(piece.Position)));
            yield return null;
            var offset = piece.Position - cam.ScreenToWorld(_rig.ToLogical(Pixel(cam.WorldToScreen(piece.Position))));
            Press(_mouse.leftButton);
            yield return null;
            Assert.AreSame(piece, table.Held, "pegou a peça");
            Set(_mouse.position, Pixel(cam.WorldToScreen(piece.Target - offset + new double2(2, 2))));
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            Assert.IsTrue(piece.Placed, "encaixou");
            CollectionAssert.Contains(surface.Placed, piece.Shape.SourceIndex);
        }

        [UnityTest]
        public IEnumerator Preview_DirtyPieces_MouseRubsInTheTrayWithoutGrabbingOrPanning()
        {
            // D03 · HTML: ts põe as sujas na bandeja de limpeza e tira as outras da mesa; no preparar, o aperto numa
            // suja começa o traço do pano (K), que esfrega pelo caminho do ponteiro e não pega a peça nem arrasta a mesa.
            yield return LoadScene();
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            var surface = Object.FindAnyObjectByType<TableSurface>();
            preview.DirtyPieces = 3;
            yield return null;
            var table = preview.Table;
            Assert.AreEqual(BenchStage.Prepare, preview.Cleaning.Stage);
            var tray = table.Pieces.Where(p => p.InCleaningTray).ToList();
            Assert.AreEqual(3, tray.Count);
            Assert.AreEqual(3, surface.Loose.Count, "só as da bandeja ficam na mesa");
            Assert.IsTrue(tray.All(p => p.Scale >= 1), "na escala da bandeja");

            var cam = _rig.Model;
            var before = Copy(cam);
            var piece = tray[0];
            var fraction = piece.Dirt.CleanFraction();
            var r = math.max(piece.Shape.RawBounds.z, piece.Shape.RawBounds.w) * table.BoardScale * piece.Scale * .4;
            Set(_mouse.position, Pixel(cam.WorldToScreen(piece.Position + new double2(-r, -r))));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Assert.IsTrue(preview.Cleaning.Stroking, "o aperto na suja começa o traço");
            for (var k = 1; k <= 8; k++)
            {
                var t = k / 8.0;
                Set(_mouse.position, Pixel(cam.WorldToScreen(piece.Position +
                    new double2(k % 2 == 0 ? -r : r, -r + 2 * r * t))));
                yield return null;
            }
            Release(_mouse.leftButton);
            yield return null;
            Assert.IsFalse(preview.Cleaning.Stroking, "soltou");
            Assert.IsNull(table.Held, "o pano não pega a peça");
            Assert.Greater(piece.Dirt.Clean ? 1 : piece.Dirt.CleanFraction(), fraction, "o pano esfregou a peça");
            AssertTarget(before, cam, "a mesa não andou");
        }

        [UnityTest]
        public IEnumerator Preview_PlacedDirtyPiece_StaysOffTheGlassLayerUntilCleanAndDry()
        {
            // D03 · HTML: desenhar, a encaixada ainda suja (ou úmida) sai das camadas (_atualizarCamadas) e é desenhada
            // sozinha no alvo, com a sujeira; limpa e seca, volta à camada do vidro.
            yield return LoadScene();
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            var surface = Object.FindAnyObjectByType<TableSurface>();
            preview.DirtyPieces = 3;
            yield return null;
            var table = preview.Table;
            preview.Cleaning.Assemble(_rig.Model);
            table.FinishMotion();
            yield return null;
            var piece = table.Pieces.First(p => p.Dirt != null && !p.Dirt.Clean && !p.Placed);
            while (piece.Rotation != 0) table.Rotate(piece);
            if (piece.Back) table.Flip(piece);
            table.FinishMotion();
            piece.Position = piece.Target;
            table.Grab(piece, piece.Target);
            Assert.IsTrue(table.Drop(), "encaixou suja");
            piece.Dirt.Rub(.5, .5, .3, .3);
            yield return null;
            yield return null;
            CollectionAssert.DoesNotContain(surface.Placed, piece.Shape.SourceIndex, "fora da camada enquanto suja");
            // D04 · o acender do encaixe (LightUp) vem à parte, por cima.
            var drawn = surface.Loose.Single(l => l.Index == piece.Shape.SourceIndex && l.LightUp == 0);
            Assert.IsTrue(drawn.Placed, "desenhada como encaixada");
            Assert.AreSame(piece.Dirt, drawn.Dirt);
            Assert.AreEqual(piece.Target.x, drawn.Position.x, 1e-9);
            Assert.AreEqual(piece.Target.y, drawn.Position.y, 1e-9);
            Assert.AreEqual(0, drawn.Angle);

            piece.Dirt.CleanAll();
            for (var k = 0; k < 600 && piece.Dirt.Active; k++) yield return null;
            Assert.IsFalse(piece.Dirt.Active, "secou");
            yield return null;
            CollectionAssert.Contains(surface.Placed, piece.Shape.SourceIndex, "limpa e seca, volta à camada");
            Assert.IsFalse(surface.Loose.Any(l => l.Index == piece.Shape.SourceIndex));
        }

        [UnityTest]
        public IEnumerator Preview_CompleteTable_SoldersWithTheMouseTheGamepadCursorAndTheKeyboard()
        {
            // HTML: o passo do montar com completo chama ca depois do momento de janela (3,3 s); com S = "soldar",
            // pointerdown, pointermove e pointerup vão a r2.baixo, r2.mover e r2.cima, e a mesa não se arrasta.
            yield return LoadScene();
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            var cursor = Object.FindAnyObjectByType<TableGamepadCursor>();
            var table = preview.Table;
            foreach (var p in table.Pieces) table.PlaceDirect(p);
            table.FinishMotion();
            Assert.IsTrue(table.Complete, "mesa completa");
            yield return null;
            Assert.IsNull(preview.Solder, "a solda espera o momento de janela");
            // D05 · HTML: gw103_janela, o tabuleiro grande e centrado enquanto a interface some.
            Assert.IsTrue(preview.WindowMoment, "o momento de janela começou");
            var window = new TableCamera();
            window.FocusWindow(true);
            Assert.AreEqual(window.TargetZoom, _rig.Model.TargetZoom, 1e-9, "a câmera enquadra o vitral");
            Assert.AreEqual(window.TargetX, _rig.Model.TargetX, 1e-9);
            Assert.AreEqual(window.TargetY, _rig.Model.TargetY, 1e-9);
            var start = Time.realtimeSinceStartupAsDouble;
            while (preview.Solder == null && Time.realtimeSinceStartupAsDouble - start < 8) yield return null;
            var solder = preview.Solder;
            Assert.IsNotNull(solder, "passou a soldar");
            Assert.IsFalse(preview.WindowMoment, "o momento acabou");
            Assert.AreEqual(1, _rig.Model.TargetZoom, 1e-12, "a solda volta ao tabuleiro (HTML: ca → focarTabuleiro)");
            Assert.GreaterOrEqual(Time.realtimeSinceStartupAsDouble - start, TableSolder.StartDelay - .1);
            Assert.AreEqual(BenchStage.Solder, preview.Cleaning.Stage);
            Assert.AreEqual(SolderState.Waiting, solder.State);
            Assert.AreEqual(5, solder.Plan.Keys.Count, "solda curta");

            // A camada da solda desenha as marcas das juntas abertas, a base e o ferro (HTML: desenhar): um quad por
            // forma, e um por trecho da linha quebrada (a mola da base e a ponta do ferro).
            var layer = Object.FindAnyObjectByType<TableSolderLayer>();
            Assert.IsNotNull(layer, "a mesa tem a camada da solda");
            Assert.AreSame(solder, layer.Solder);
            yield return null;
            Assert.Greater(layer.Shapes.Count, 0, "desenha as juntas");
            var vertices = layer.GetComponent<MeshFilter>().sharedMesh.vertexCount;
            Assert.AreEqual(0, vertices % 4, "quads");
            Assert.Greater(vertices, layer.Shapes.Count * 4, "a mola da base tem um quad por trecho");

            // Os rótulos de texto por cima da mesa, pela Localization (HTML: "Pontos k de n", em português só).
            var overlay = Object.FindAnyObjectByType<SolderOverlayView>();
            Assert.IsNotNull(overlay, "a cena tem os textos da solda");
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("en");
            yield return null;
            Assert.AreEqual("Joints 0 of 5", overlay.PointsText);
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            yield return null;
            Assert.AreEqual("Pontos 0 de 5", overlay.PointsText);
            Assert.IsNull(overlay.MeterText, "sem junta sob o ponteiro, sem dica");
            CollectionAssert.AreEqual(
                new[] { "1", "Segure o ferro na junção", "2", "Solte na faixa dourada", "Setas", "Espaço", "no teclado" },
                overlay.HintTexts.ToList(), "a barra de dicas do gesto (HTML: _gwUI)");
            Assert.IsNull(overlay.NoteText, "sem tutorial, sem bilhete");

            var cam = _rig.Model;
            cam.FocusBoard(true);
            var expected = Reference();
            var key = solder.Plan.Keys[0];
            Set(_mouse.position, Pixel(cam.WorldToScreen(key.Position)));
            yield return null;
            Assert.AreSame(key, solder.Hover, "o ponteiro marca a junta");
            yield return null;
            Assert.AreEqual("segure", overlay.MeterText, "a dica do medidor sobre a junta");
            Press(_mouse.leftButton);
            yield return null;
            Assert.AreSame(key, solder.Held, "o botão esquerdo segura o ferro na junta");
            Release(_mouse.leftButton);
            yield return null;
            Assert.IsNull(solder.Held, "soltar o botão solta o ferro");
            Assert.IsFalse(key.Seated, "toque curto não fecha a junta");
            yield return null;
            CollectionAssert.AreEqual(new[] { "segure, não é clique" }, overlay.ChipTexts.ToList(),
                "o chip do toque curto (HTML: _gwChip)");

            var other = solder.Plan.Keys[1];
            cursor.Model.Position = cam.WorldToScreen(other.Position);
            Press(_gamepad.buttonSouth);
            yield return null;
            Assert.AreSame(other, solder.Held, "A segura o ferro na junta do cursor");
            Release(_gamepad.buttonSouth);
            yield return null;
            Assert.IsNull(solder.Held);

            // Teclado (HTML: teclaChave): a seta escolhe a junta, e o Espaço segura e solta o ferro nela. Sem o
            // gamepad, porque o cursor puxado para a junta anda e tira o foco, como o pointermove do dc no HTML.
            InputSystem.RemoveDevice(_gamepad);
            yield return null;
            Press(_keyboard.rightArrowKey);
            yield return null;
            var focus = solder.Focus;
            Assert.IsNotNull(focus, "a seta escolhe uma junta");
            Release(_keyboard.rightArrowKey);
            Press(_keyboard.spaceKey);
            yield return null;
            Assert.AreSame(focus, solder.Held, "Espaço segura o ferro na junta do foco");
            Release(_keyboard.spaceKey);
            yield return null;
            Assert.IsNull(solder.Held, "soltar o Espaço solta o ferro");

            Set(_mouse.position, Pixel(new double2(200, 200)));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            yield return null;
            CollectionAssert.Contains(overlay.ChipTexts.ToList(), "o ferro vai nas junções marcadas",
                "o aviso do aperto fora das juntas");
            Set(_mouse.position, Pixel(new double2(400, 300)));
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            Assert.AreEqual(5, solder.Plan.Keys.Count(j => !j.Seated), "nenhuma junta fechou");
            AssertTarget(expected, _rig.Model, "na solda a mesa não se arrasta");

            // Fecha as juntas soltando o ferro no meio da faixa dourada; a luz corre a rede e a camada pinta a rede
            // acesa (HTML: _canvasJuntas em screen, recortado pelo círculo da luz).
            start = Time.realtimeSinceStartupAsDouble;
            while (solder.State == SolderState.Waiting && Time.realtimeSinceStartupAsDouble - start < 30)
            {
                var open = solder.OpenKeys.FirstOrDefault();
                if (open == null || solder.Cascade != null || !solder.Press(open.Position))
                {
                    yield return null;
                    continue;
                }
                var band = solder.Band(open);
                while (solder.Held != null && solder.HeldTime / solder.Duration(open) < (band.x + band.y) / 2)
                    yield return null;
                solder.Release();
                yield return null;
            }
            while (solder.State != SolderState.Light && Time.realtimeSinceStartupAsDouble - start < 30)
                yield return null;
            Assert.AreEqual(SolderState.Light, solder.State, "a luz corre a rede");
            yield return null;
            Assert.IsNotNull(layer.NetworkTexture, "o canvas da rede");
            Assert.AreEqual(6, layer.NetworkIndexCount, "um quad da rede acesa");
            Assert.AreEqual(3, layer.GetComponent<MeshFilter>().sharedMesh.subMeshCount, "formas, rede, formas");

            // O selo de latão do fim (HTML: gwSelo), uma vez; a contagem some com a luz.
            Assert.AreNotEqual(SolderSeal.None, solder.Seal);
            int n = solder.Plan.Keys.Count, clean = solder.SealCleanDrops;
            var seal = solder.Seal == SolderSeal.Master ? $"solda de mestre · {n} de {n} gotas limpas"
                : solder.Seal == SolderSeal.Clean ? $"solda limpa · {clean} de {n} gotas limpas"
                : $"solda firme · {n} pontos";
            Assert.AreEqual(seal, overlay.SealText);
            Assert.IsNull(overlay.PointsText, "sem a contagem na luz");
            CollectionAssert.IsEmpty(overlay.ChipTexts.ToList(), "sem chips na luz");
            CollectionAssert.IsEmpty(overlay.HintTexts.ToList(), "sem a barra de dicas na luz");
        }

        [UnityTest]
        public IEnumerator Preview_FirstSolder_ShowsAdasNoteUntilTheFirstDrop()
        {
            // HTML: _gwTutSet, o bilhete da Ada na primeira solda feita à mão: leve o ferro, segure, solte na faixa; a
            // primeira gota boa ou limpa encerra o tutorial.
            yield return LoadScene();
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            typeof(TablePiecesPreview).GetField("_solderTutorial",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(preview, true);
            var table = preview.Table;
            foreach (var p in table.Pieces) table.PlaceDirect(p);
            table.FinishMotion();
            var start = Time.realtimeSinceStartupAsDouble;
            while (preview.Solder == null && Time.realtimeSinceStartupAsDouble - start < 8) yield return null;
            var solder = preview.Solder;
            Assert.IsNotNull(solder, "passou a soldar");
            var overlay = Object.FindAnyObjectByType<SolderOverlayView>();
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            yield return null;
            yield return null;
            Assert.AreEqual(("Leve o ferro até a junção que pisca.", (string)null), overlay.NoteText, "o primeiro bilhete");

            // E08 · HTML: prim && gwFerrCard("ferro"): o cartão do ferro abre na primeira solda e segura a mesa até o
            // "Entendi".
            var card = Object.FindAnyObjectByType<ToolCardView>();
            Assert.IsTrue(card.Shown, "o cartão do ferro");
            Assert.AreEqual("Ferro de solda", card.TextOf("card-name"));
            yield return new WaitForSeconds(.7f);
            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(card.Shown);

            var cam = _rig.Model;
            cam.FocusBoard(true);
            var key = solder.Plan.Keys[0];
            Set(_mouse.position, Pixel(cam.WorldToScreen(key.Position)));
            yield return null;
            yield return null;
            Assert.AreEqual(("Agora segure. O estanho vai derretendo e o ponteiro anda.", "Segure o clique"),
                overlay.NoteText, "sobre a junta");

            // Segura até o meio da faixa larga do tutorial e solta.
            Press(_mouse.leftButton);
            yield return null;
            yield return null;
            Assert.AreEqual(("Solte quando o ponteiro entrar na faixa dourada.", "Solte na faixa dourada"),
                overlay.NoteText, "com o ferro seguro");
            var band = solder.Band(key);
            start = Time.realtimeSinceStartupAsDouble;
            while (solder.HeldTime / solder.Duration(key) < (band.x + band.y) / 2 &&
                   Time.realtimeSinceStartupAsDouble - start < 5)
                yield return null;
            Release(_mouse.leftButton);
            yield return null;
            yield return null;
            Assert.IsTrue(key.Seated, "a gota assentou");
            Assert.IsFalse(solder.TutorialActive, "o tutorial acabou");
            var final = solder.TutorialStep == SolderTutorialStep.Clean
                ? "Isso, gota limpa. As outras são do mesmo jeito."
                : "Já segura. Mais no meio da faixa, ela sai limpa. As outras são do mesmo jeito.";
            Assert.AreEqual((final, (string)null), overlay.NoteText, "o bilhete final");
        }

        [UnityTest]
        public IEnumerator Preview_AfterSolder_PolishesTheChalkDustWithTheMouse()
        {
            // D07 · HTML: aoFim da solda → ftq_polir: o pó de giz cobre o vitral, o pano tira o pó por onde passa
            // segurando, e a 90% o polimento acaba e o pó sai (na hora com o movimento reduzido) → seguir.
            yield return LoadScene();
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            typeof(TablePiecesPreview).GetField("_automaticSolder",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(preview, true);
            var table = preview.Table;
            foreach (var p in table.Pieces) table.PlaceDirect(p);
            table.FinishMotion();
            var start = Time.realtimeSinceStartupAsDouble;
            while (preview.Polish == null && Time.realtimeSinceStartupAsDouble - start < 20) yield return null;
            var polish = preview.Polish;
            Assert.IsNotNull(polish, "a solda automática acabou e o polimento começou");
            Assert.AreEqual(BenchStage.Polish, preview.Cleaning.Stage);
            var layer = Object.FindAnyObjectByType<TablePolishLayer>();
            Assert.IsNotNull(layer, "a mesa tem a camada do pó");
            Assert.AreSame(polish, layer.Polish);
            Assert.IsTrue(layer.GetComponent<MeshRenderer>().enabled, "o pó aparece");
            Assert.Greater(layer.GetComponent<MeshFilter>().sharedMesh.triangles.Length, 0, "a silhueta");

            // A tela do polimento: o botão de pular e a dica, pela Localization (HTML: polir.pular, polir.dica).
            var overlay = Object.FindAnyObjectByType<PolishOverlayView>();
            Assert.IsNotNull(overlay, "a cena tem a tela do polimento");
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            yield return null;
            Assert.AreEqual("Pular polimento", overlay.SkipText);
            Assert.AreEqual("Segure o botão e passe o pano sobre o vitral até tirar todo o pó.", overlay.HintText);

            var cam = _rig.Model;
            cam.FocusBoard(true);
            yield return null;
            var origin = TableBoardFit.For(preview.Glass).Origin;
            var dust = polish.Dust;
            var center = new double2(dust.Width / 2, dust.Height / 2);
            var before = LayerAlpha(layer, center);
            Assert.Greater(before, 0, "há pó no meio");

            // Mover sem segurar não tira pó.
            Set(_mouse.position, Pixel(cam.WorldToScreen(origin + center)));
            yield return null;
            yield return null;
            Assert.AreEqual(0, dust.Progress, 1e-12);

            Press(_mouse.leftButton);
            yield return null;
            yield return null;
            Assert.Greater(dust.Progress, 0, "o aperto tira pó");
            Assert.Greater(layer.StampsErased, 0, "a estampa apagou as camadas");
            Assert.Less(LayerAlpha(layer, center), before, "o pó do meio diminuiu");
            Release(_mouse.leftButton);
            yield return null;

            // O pano tira o pó onde passa, não no lugar espelhado: um aperto perto do topo apaga o topo e deixa o pé.
            var top = new double2(dust.Width / 2, dust.Height * .22);
            var bottom = new double2(dust.Width / 2, dust.Height * .78);
            var topBefore = LayerAlpha(layer, top);
            var bottomBefore = LayerAlpha(layer, bottom);
            Set(_mouse.position, Pixel(cam.WorldToScreen(origin + top)));
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            yield return null;
            Assert.Less(LayerAlpha(layer, top), topBefore, "o pó do topo diminuiu");
            Assert.AreEqual(bottomBefore, LayerAlpha(layer, bottom), 1e-3, "o pó do pé ficou");

            for (double y = 20; y < dust.Height && !polish.Finished; y += 40)
                for (double x = 0; x <= dust.Width && !polish.Finished; x += 15)
                {
                    Set(_mouse.position, Pixel(cam.WorldToScreen(origin + new double2(x, y))));
                    yield return null;
                }
            Release(_mouse.leftButton);
            yield return null;
            Assert.IsTrue(polish.Finished, "tirou 90% do pó");
            Assert.IsTrue(polish.Polished);
            Assert.IsTrue(preview.PolishDone, "com o movimento reduzido, o pó sai na hora");
            Assert.IsNull(preview.Polish);
            Assert.IsNull(layer.Polish);
            Assert.IsFalse(layer.GetComponent<MeshRenderer>().enabled, "o pó saiu");
            yield return null;
            Assert.IsNull(overlay.SkipText, "o botão sai no fim");
            Assert.IsNull(overlay.HintText, "a dica sai no fim");
            Assert.AreEqual(polish.Seal == PolishSeal.Corners ? "limpo até os cantos" : "vidro limpo", overlay.SealText,
                "o selo de latão do fim (HTML: gwSelo)");
        }

        [UnityTest]
        public IEnumerator Preview_Polish_SkipButtonEndsWithoutSealAndKeepsTheDust()
        {
            // D07 · HTML: o botão "Pular polimento" chama fim(true): sem o polido e sem o selo; o aperto sobre ele não
            // pega o pano.
            yield return LoadScene();
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            typeof(TablePiecesPreview).GetField("_automaticSolder",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(preview, true);
            var table = preview.Table;
            foreach (var p in table.Pieces) table.PlaceDirect(p);
            table.FinishMotion();
            var start = Time.realtimeSinceStartupAsDouble;
            while (preview.Polish == null && Time.realtimeSinceStartupAsDouble - start < 20) yield return null;
            var polish = preview.Polish;
            Assert.IsNotNull(polish, "o polimento começou");
            var overlay = Object.FindAnyObjectByType<PolishOverlayView>();
            // Espera o botão ter lugar e tamanho estáveis no painel (o layout do UI Toolkit vem um quadro depois).
            var bound = Rect.zero;
            for (var k = 0; k < 60; k++)
            {
                yield return null;
                var b = overlay.SkipButton.worldBound;
                if (b.width > 0 && b == bound) break;
                bound = b;
            }
            Assert.Greater(bound.width, 0, "o botão tem tamanho");

            Set(_mouse.position, PanelToPixel(overlay.SkipButton, bound.center));
            yield return null;
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            yield return null;
            Assert.IsTrue(polish.Finished, "pulou");
            Assert.IsFalse(polish.Polished);
            Assert.AreEqual(0, polish.Dust.Progress, 1e-12, "o aperto no botão não passou o pano");
            Assert.IsTrue(preview.PolishDone);
            Assert.IsNull(overlay.SkipText);
            Assert.IsNull(overlay.SealText, "sem selo ao pular");
        }

        // Do ponto do painel do elemento ao pixel da janela (y para cima), pela escala do painel.
        private static Vector2 PanelToPixel(VisualElement e, Vector2 panelPoint)
        {
            var p0 = RuntimePanelUtils.ScreenToPanel(e.panel, Vector2.zero);
            var p1 = RuntimePanelUtils.ScreenToPanel(e.panel, new Vector2(100, 100));
            var scale = (p1 - p0) / 100;
            var screen = new Vector2((panelPoint.x - p0.x) / scale.x, (panelPoint.y - p0.y) / scale.y);
            return new Vector2(screen.x, Screen.height - screen.y);
        }

        // O alfa da primeira camada do pó no ponto do tabuleiro, lido da textura das camadas.
        private static float LayerAlpha(TablePolishLayer layer, double2 board)
        {
            var rt = layer.Layers;
            var tex = new Texture2D(1, 1, TextureFormat.RGBAHalf, false, true);
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var x = (int)board.x;
            var y = rt.height - 1 - (int)board.y;
            tex.ReadPixels(new Rect(x, y, 1, 1), 0, 0, false);
            tex.Apply();
            RenderTexture.active = previous;
            var a = tex.GetPixel(0, 0).r;
            Object.Destroy(tex);
            return a;
        }

        [UnityTest]
        public IEnumerator Preview_LeadCut_OpensOnePiecePerCell()
        {
            // HTML: o corte de chumbo não tem tabela de tamanhos (t5 dá null): cada célula do chumbo é uma peça.
            yield return LoadScene();
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            var surface = Object.FindAnyObjectByType<TableSurface>();
            preview.Cut = CutKind.Lead;
            yield return null;
            var table = preview.Table;
            Assert.AreEqual(CutKind.Lead, table.Kind);
            Assert.IsTrue(table.Pieces.All(p => !p.IsLead));
            Assert.AreEqual(table.Pieces.Count(p => !p.Placed), surface.Loose.Count);
        }

        [UnityTest]
        public IEnumerator Preview_V10LeadCut_OpensTheCuttingTableThenPilesByColour()
        {
            // D02 · HTML: o gancho da bancada abre a mesa de corte na primeira vez (gw10_ativo, !E.cortado); a mesa
            // cobre a bancada; concluir grava as folhas e o cortado, repinta o vitral e faz os montes por cor.
            yield return LoadScene();
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            var view = Object.FindAnyObjectByType<CuttingTableView>();
            var input = Object.FindAnyObjectByType<TablePieceInput>();
            preview.WindowId = "V01";
            preview.Cut = CutKind.Lead;
            yield return null;
            yield return null;
            var cutting = preview.Cutting;
            Assert.IsNotNull(cutting, "a mesa de corte abriu");
            Assert.AreSame(cutting, view.Table);
            Assert.IsTrue(view.Shown);
            Assert.IsFalse(input.enabled, "a bancada não recebe a entrada com a mesa aberta");
            Assert.IsFalse(Object.FindAnyObjectByType<TableCameraInput>().enabled);

            cutting.Choose(1);
            cutting.HouseCut();
            var start = Time.realtimeSinceStartupAsDouble;
            while (preview.Cutting != null && Time.realtimeSinceStartupAsDouble - start < 3) yield return null;
            Assert.IsNull(preview.Cutting, "a mesa sumiu");
            Assert.IsFalse(view.Shown);
            Assert.IsTrue(input.enabled, "a bancada volta a receber a entrada");
            Assert.IsTrue(preview.Record.CutDone);
            Assert.AreEqual(1, preview.Record.Sheets[cutting.Families[0]]);
            Assert.AreEqual(cutting.Families.Count, preview.Record.Sheets.Count);

            // Cada peça solta fica no lado do monte da sua cor.
            var cut = CutGenerator.Generate(preview.Glass, CutKind.Lead, 48);
            var loose = preview.Table.Pieces.Where(p => !p.Placed && !p.Hidden).ToList();
            var piles = CutPiles.Arrange(SheetOptions.FamilyOrder
                .Select(f => (f, loose.Where(p => cut.Pieces[p.Shape.SourceIndex].Traits.Family == f)
                    .Sum(p => p.Shape.Area)))
                .Where(a => a.Item2 > 0).ToList());
            foreach (var p in loose)
            {
                var side = piles.Single(z => z.Family == cut.Pieces[p.Shape.SourceIndex].Traits.Family).Side;
                var x = _rig.Model.WorldToScreen(p.Position).x;
                Assert.AreEqual(side == 0, x < 960, $"peça {p.Shape.Index} no lado do monte");
            }

            // Abrir a mesa de novo (a mesma encomenda) não abre o corte.
            preview.Show();
            yield return null;
            Assert.IsNull(preview.Cutting);
        }

        [UnityTest]
        public IEnumerator Preview_TheHouseCuts_PilesWithoutTheCuttingTable()
        {
            // D02 · HTML: oficio.corte "automatica": E.cortado e os montes, sem a mesa.
            yield return LoadScene();
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            preview.HouseCuts = true;
            preview.WindowId = "V01";
            preview.Cut = CutKind.Lead;
            yield return null;
            Assert.IsNull(preview.Cutting);
            Assert.IsFalse(Object.FindAnyObjectByType<CuttingTableView>().Shown);
            Assert.IsTrue(preview.Record.CutDone);
            Assert.IsTrue(Object.FindAnyObjectByType<TablePieceInput>().enabled);
        }

        [UnityTest]
        public IEnumerator Keys_BorderLeadGatherSpread_UseTheTableTools()
        {
            // D08 · HTML: vs, B e K ligam e desligam o filtro "Ver só" na montagem; J junta as soltas fora do filtro
            // à esquerda; E espalha de novo.
            yield return LoadScene();
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            preview.DirtyPieces = 0;
            preview.Cut = CutKind.Classic;
            yield return null;
            var table = preview.Table;

            yield return Tap(_keyboard.bKey);
            Assert.AreEqual(TableFilter.Border, table.Filter);
            var inner = table.Pieces.First(p => !p.Placed && !p.Shape.Border);
            Assert.AreEqual(.25, table.PieceFade(inner));
            yield return Tap(_keyboard.kKey);
            Assert.AreEqual(TableFilter.Lead, table.Filter);
            yield return Tap(_keyboard.kKey);
            Assert.AreEqual(TableFilter.None, table.Filter);

            var before = table.Pieces.Where(p => !p.Placed).ToDictionary(p => p, p => p.Position);
            yield return Tap(_keyboard.jKey);
            table.FinishMotion();
            Assert.IsTrue(before.Any(kv => !kv.Key.Position.Equals(kv.Value)), "o juntar mexeu as soltas");
            var gathered = table.Pieces.Where(p => !p.Placed).Select(p => p.Position.x).Max();
            Assert.Less(gathered, TableLayout.Board.x, "todas à esquerda do tabuleiro");

            yield return Tap(_keyboard.eKey);
            table.FinishMotion();
            Assert.Greater(table.Pieces.Where(p => !p.Placed).Select(p => p.Position.x).Max(), gathered,
                "o espalhar abriu de novo");
        }

        [UnityTest]
        public IEnumerator Preview_StructureCut_LeadFirstThenTheGlassBoxOpens()
        {
            // HTML: no corte de estrutura as tiras de chumbo vêm primeiro, sobre os feltros (_feltroSob); o vidro fica
            // no monte dentro da caixa, sob a tampa (caixaAberta 0), até a rede fechar (redeCompleta); o brilho corre
            // 1,5 s, a caixa abre em ,6 s e as peças se espalham.
            yield return LoadScene();
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            var surface = Object.FindAnyObjectByType<TableSurface>();
            preview.Cut = CutKind.Structure;
            yield return null;
            var table = preview.Table;
            Assert.AreEqual(CutKind.Structure, table.Kind);
            var leads = table.Pieces.Where(p => p.IsLead).ToList();
            Assert.Greater(leads.Count, 0);
            Assert.Greater(surface.Felts.Count, 0, "feltros sob as tiras");
            Assert.AreEqual(table.Felts.Count, surface.Felts.Count);
            Assert.AreEqual(0, surface.GlassBoxOpen, "a caixa fechada na mesa");
            Assert.AreEqual(table.Pieces.Count, surface.Loose.Count, "as tiras e o vidro na caixa");

            // Todas as tiras menos uma no lugar pela mesa; a última com o mouse, por um ponto da própria tira.
            var cam = _rig.Model;
            foreach (var p in leads.Skip(1))
            {
                while (p.Rotation != 0) table.Rotate(p);
                table.MoveTo(p, p.Target);
                Assert.IsTrue(table.TrySnap(p), "a tira encaixa");
            }
            var piece = leads[0];
            while (piece.Rotation != 0) table.Rotate(piece);
            table.BringToFront(piece);
            table.FinishMotion();
            var onStrip = piece.Position + (piece.Shape.Paths[0][0] - piece.Shape.Center);
            Assume.That(table.PieceNear(onStrip, cam.Zoom), Is.SameAs(piece), "o ponto cai na tira");
            Set(_mouse.position, Pixel(cam.WorldToScreen(onStrip)));
            yield return null;
            var offset = piece.Position - cam.ScreenToWorld(_rig.ToLogical(Pixel(cam.WorldToScreen(onStrip))));
            Press(_mouse.leftButton);
            yield return null;
            Assert.AreSame(piece, table.Held, "pegou a tira");
            Set(_mouse.position, Pixel(cam.WorldToScreen(piece.Target - offset + new double2(2, 2))));
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            Assert.IsTrue(piece.Placed, "a tira encaixou");
            CollectionAssert.AreEquivalent(leads.Select(p => p.Shape.SourceIndex), surface.PlacedLead);
            Assert.IsTrue(table.LeadNetworkComplete);
            Assert.GreaterOrEqual(table.NetworkShine, 0, "o brilho da rede começou");
            Assert.AreEqual(table.NetworkShine, surface.NetworkShine, "o brilho chega à mesa");
            Assert.Less(surface.GlassBoxOpen, 1, "a caixa ainda fechada");
            var start = Time.realtimeSinceStartupAsDouble;
            while (table.GlassBoxOpen < 1 && Time.realtimeSinceStartupAsDouble - start < 5) yield return null;
            Assert.AreEqual(1, table.GlassBoxOpen, "a caixa abriu");
            Assert.GreaterOrEqual(Time.realtimeSinceStartupAsDouble - start, 1.5, "depois do brilho da rede");
            yield return null;
            Assert.AreEqual(1, surface.GlassBoxOpen);
            Assert.AreEqual(1, surface.NetworkShine, "o brilho acabou");
            Assert.AreEqual(table.Pieces.Count(p => !p.IsLead && !p.Placed), surface.Loose.Count, "o vidro na mesa");
            Assert.IsTrue(surface.Loose.All(l => !l.IsLead));
        }
    }
}
