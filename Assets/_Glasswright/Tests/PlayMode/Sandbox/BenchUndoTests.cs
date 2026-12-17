using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D11 · o Ctrl+Z na cena da mesa (HTML: atalho desfazer, d1 e d2; prefab Hud_BenchNotices): o juntar se desfaz, as
    /// peças voltam e o aviso aparece no canto; sem passo, o aviso "Nada para desfazer"; o Z sozinho não desfaz.
    /// </summary>
    public sealed class BenchUndoTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Keyboard _keyboard;
        private TablePiecesPreview _preview;
        private TableCameraRig _rig;
        private BenchNoticesView _notices;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Load()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            _preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            _preview.DirtyPieces = 0;
            _preview.ToolIntroOn = false;
            _preview.Cut = CutKind.Classic;
            _preview.Size = 48;
            yield return null;
            yield return null;
            _rig = Object.FindAnyObjectByType<TableCameraRig>();
            _notices = Object.FindAnyObjectByType<BenchNoticesView>();
            Assert.IsNotNull(_notices, "cena sem os avisos da mesa");
            yield return new WaitForSeconds(.4f);
        }

        private IEnumerator Tap(KeyControl key, bool ctrl)
        {
            if (ctrl) Press(_keyboard.leftCtrlKey);
            Press(key);
            yield return null;
            Release(key);
            if (ctrl) Release(_keyboard.leftCtrlKey);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CtrlZ_AfterGather_PiecesGoBackAndTheNoticeShows()
        {
            yield return Load();
            var table = _preview.Table;
            table.FinishMotion();
            var before = table.Pieces.Where(p => !p.Placed && !p.OffTable && p.Cluster == null && !table.IsLocked(p))
                .ToDictionary(p => p, p => p.Position);
            table.Gather(_rig.Model);
            table.FinishMotion();
            Assert.IsTrue(table.History.CanUndo);

            yield return Tap(_keyboard.zKey, false);
            Assert.IsTrue(table.History.CanUndo, "o Z sozinho não desfaz");

            yield return Tap(_keyboard.zKey, true);
            Assert.IsFalse(table.History.CanUndo);
            yield return new WaitForSeconds((float)TableHistory.SlideBack + .1f);
            table.FinishMotion();
            foreach (var kv in before) Assert.AreEqual(kv.Value, kv.Key.Position);
            CollectionAssert.AreEqual(new[] { _notices.Text("bench.undo.juntar") }, _notices.ShownTexts.ToArray());

            yield return Tap(_keyboard.zKey, true);
            CollectionAssert.AreEqual(new[] { _notices.Text("bench.undo.juntar"), _notices.Text("bench.undo.nada") },
                _notices.ShownTexts.ToArray(), "sem passo, o aviso de nada");
        }
    }
}
