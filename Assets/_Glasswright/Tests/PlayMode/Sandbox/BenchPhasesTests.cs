using System.Collections;
using System.Linq;
using System.Reflection;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D04 · a barra de fases na cena da mesa (HTML: .t06-fases, o4, ra; prefab Hud_BenchPhases): os passos da mesa,
    /// o aceso com o anel do radial, os cadeados depois dele, a solda acesa depois do momento de janela e a barra
    /// escondida com um passo só.
    /// </summary>
    public sealed class BenchPhasesTests : InputTestFixture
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

        [UnityTest]
        public IEnumerator Phases_RingThenSolderLit_AndHiddenWithOneStep()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            SetField(preview, "_automaticSolder", false);
            SetField(preview, "_polishMode", PolishMode.Gesture);
            preview.DirtyPieces = 2;
            preview.ToolIntroOn = false;
            preview.Cut = CutKind.Radial;
            preview.Size = 48;
            var view = Object.FindAnyObjectByType<BenchPhasesView>();
            Assert.IsNotNull(view, "cena sem a barra de fases");
            for (var k = 0; k < 120 && view.Text("bench.phase.clean") == null; k++) yield return null;
            yield return null;
            yield return null;

            // Com sujas: Limpar · Montar · Soldar · Polir, o limpar aceso e o resto trancado.
            Assert.IsTrue(view.Shown);
            CollectionAssert.AreEqual(new[]
            {
                view.Text("bench.phase.clean"), view.Text("bench.phase.assemble"), view.Text("bench.phase.solder"),
                view.Text("bench.phase.polish"),
            }, view.StepTexts);
            Assert.AreEqual(view.Text("bench.phase.clean"), view.ActiveText);
            Assert.AreEqual(3, view.LockedCount);

            // Sem sujas: o montar aceso com o anel do radial.
            preview.DirtyPieces = 0;
            yield return null;
            yield return null;
            var table = preview.Table;
            var rings = table.RingCount;
            Assert.AreEqual(view.Text("bench.phase.assemble") + " · " + view.Text("bench.phase.sub.ring", 1, rings),
                view.ActiveText);
            Assert.AreEqual(2, view.LockedCount);
            foreach (var p in table.Pieces.Where(p => p.Shape.Ring == 0).ToList()) table.PlaceDirect(p);
            yield return null;
            yield return null;
            Assert.AreEqual(view.Text("bench.phase.assemble") + " · " + view.Text("bench.phase.sub.ring", 2, rings),
                view.ActiveText);

            // A mesa completa: a barra sai no momento de janela e volta com a solda acesa.
            foreach (var p in table.Pieces.Where(p => !p.Placed).ToList()) table.PlaceDirect(p);
            table.FinishMotion();
            yield return null;
            yield return null;
            Assert.IsFalse(view.Shown, "HTML: o momento de janela esconde a interface da mesa");
            var start = Time.realtimeSinceStartupAsDouble;
            while (preview.Solder == null && Time.realtimeSinceStartupAsDouble - start < 20) yield return null;
            yield return null;
            yield return null;
            Assert.IsTrue(view.Shown);
            Assert.AreEqual(view.Text("bench.phase.solder"), view.ActiveText);
            Assert.AreEqual(1, view.LockedCount);

            // A solda automática e sem polimento: só o montar, e a barra some.
            SetField(preview, "_automaticSolder", true);
            SetField(preview, "_polishMode", PolishMode.Skip);
            preview.Cut = CutKind.Classic;
            yield return null;
            yield return null;
            Assert.IsFalse(view.Shown, "HTML: b6.hidden = D.length < 2");
        }
    }
}
