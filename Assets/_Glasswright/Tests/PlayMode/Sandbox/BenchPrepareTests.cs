using System.Collections;
using System.Reflection;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Table;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D03 · a tela do preparar na cena da mesa (HTML: ts, .t06-prep; prefab Hud_BenchPrepare): os rótulos da bandeja,
    /// o "Montar já" que sai do preparar com peça suja, e o "Limpar tudo" só na limpeza rápida, que limpa e monta.
    /// </summary>
    public sealed class BenchPrepareTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private static void SetField(object o, string name, object value) =>
            o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(o, value);

        private static void Press(Button button)
        {
            using var e = NavigationSubmitEvent.GetPooled();
            e.target = button;
            button.SendEvent(e);
        }

        [UnityTest]
        public IEnumerator Prepare_LabelsAndAssembleNow_AndCleanAllOnlyWhenQuick()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            preview.ToolIntroOn = false;
            preview.DirtyPieces = 3;
            var view = Object.FindAnyObjectByType<BenchPrepareView>();
            Assert.IsNotNull(view, "cena sem a tela do preparar");
            for (var k = 0; k < 120 && view.Text("bench.prep.tray") == null; k++) yield return null;
            yield return null;
            yield return null;

            // Limpeza normal: os rótulos e o "Montar já", sem o "Limpar tudo".
            Assert.AreEqual(BenchStage.Prepare, preview.Cleaning.Stage);
            Assert.IsTrue(view.Shown);
            Assert.AreEqual(view.Text("bench.prep.tray").ToUpperInvariant(), view.TextOf("prep-tray"));
            Assert.AreEqual(view.Text("bench.prep.clean").ToUpperInvariant(), view.TextOf("prep-clean"));
            Assert.AreEqual(view.Text("bench.prep.assembleNow"), view.TextOf("prep-assemble"));
            Assert.IsNull(view.TextOf("prep-clean-all"), "HTML: I7, o limpar tudo só na limpeza rápida");

            // "Montar já" sai do preparar com as peças ainda sujas.
            Press(view.AssembleButton);
            yield return null;
            yield return null;
            Assert.AreEqual(BenchStage.Assemble, preview.Cleaning.Stage);
            Assert.IsTrue(preview.Cleaning.AnyDirty);
            Assert.IsFalse(view.Shown);

            // Limpeza rápida: o "Limpar tudo" limpa as sujas e a mesa monta sozinha.
            SetField(preview, "_quickCleaning", true);
            preview.DirtyPieces = 4;
            yield return null;
            yield return null;
            Assert.AreEqual(BenchStage.Prepare, preview.Cleaning.Stage);
            Assert.AreEqual(view.Text("bench.prep.cleanAll"), view.TextOf("prep-clean-all"));
            Press(view.CleanAllButton);
            var start = Time.realtimeSinceStartupAsDouble;
            while (preview.Cleaning.Stage == BenchStage.Prepare && Time.realtimeSinceStartupAsDouble - start < 10)
                yield return null;
            Assert.IsFalse(preview.Cleaning.AnyDirty);
            Assert.AreEqual(BenchStage.Assemble, preview.Cleaning.Stage, "HTML: v6, monta ,6 s depois da última");
            yield return null;
            Assert.IsFalse(view.Shown);
        }
    }
}
