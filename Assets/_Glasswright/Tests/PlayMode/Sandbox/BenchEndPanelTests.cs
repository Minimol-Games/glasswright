using System.Collections;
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
    /// D11 · o painel do fim na cena da mesa (HTML: cs → ua, ds; prefab Hud_BenchEnd): 650 ms depois do polimento ele
    /// abre com o vitral, o corte, as peças, o tempo "sem ajuda", o primeiro tempo e o selo; a mesa não recebe a entrada;
    /// o Enter aperta o "Voltar à mesa livre", que abre a mesa de novo.
    /// </summary>
    public sealed class BenchEndPanelTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private static void SetField(object o, string name, object value) =>
            o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(o, value);

        [UnityTest]
        public IEnumerator AfterThePolish_ThePanelShowsTheTimeAndRecord_AndEnterReopensTheTable()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            SetField(preview, "_automaticSolder", true);
            SetField(preview, "_polishMode", PolishMode.Skip);
            preview.DirtyPieces = 0;
            preview.ToolIntroOn = false;
            preview.WindowId = "V04";
            preview.Cut = CutKind.Classic;
            preview.Size = 48;
            yield return null;
            yield return null;
            var view = Object.FindAnyObjectByType<BenchEndPanelView>();
            Assert.IsNotNull(view, "cena sem o painel do fim");
            var input = Object.FindAnyObjectByType<TablePieceInput>();
            preview.IntroState.Records.Clear();
            preview.IntroState.Seals.Clear();
            preview.ChallengeTable = true;
            var table = preview.Table;
            foreach (var p in table.Pieces) table.PlaceDirect(p);
            table.FinishMotion();

            var start = Time.realtimeSinceStartupAsDouble;
            while (!preview.PolishDone && Time.realtimeSinceStartupAsDouble - start < 30) yield return null;
            Assert.IsTrue(preview.PolishDone, "a solda automática e o polimento pulado terminam");
            Assert.IsFalse(view.Shown, "HTML: cs, o painel espera 650 ms");
            yield return new WaitForSeconds((float)TableEndSummary.Delay + .2f);

            var summary = preview.EndSummary;
            Assert.IsNotNull(summary);
            Assert.IsTrue(view.Shown);
            Assert.IsFalse(input.enabled, "HTML: com o painel (a2) a mesa não recebe a entrada");
            Assert.AreEqual(RecordLine.FirstTime, summary.Line);
            Assert.IsTrue(summary.Sealed);
            Assert.IsTrue(preview.IntroState.Records.ContainsKey(BenchRecords.Key("V04", "classico", table.Pieces.Count)));
            Assert.IsNotNull(view.Text("bench.end.title"), "a tabela de textos carregou");
            Assert.IsNotNull(view.Text("bench.end.firstTime"));
            Assert.AreEqual(view.Text("bench.end.title"), view.TextOf("fim-title"));
            StringAssert.StartsWith(view.Text("glass.name.V04") + " · " + view.Text("bench.cut.name.classico") + " · ",
                view.TextOf("fim-line"));
            Assert.AreEqual(view.Text("bench.end.time", TableTimer.Format(summary.Seconds)), view.TextOf("fim-time"));
            Assert.AreEqual(view.Text("bench.end.noHelp"), view.TextOf("fim-help"));
            Assert.AreEqual(view.Text("bench.end.firstTime"), view.TextOf("fim-record"));
            Assert.AreEqual(view.Text("bench.end.sealed"), view.TextOf("fim-seal"));

            Press(_keyboard.enterKey);
            yield return null;
            Release(_keyboard.enterKey);
            yield return null;
            yield return null;
            Assert.IsFalse(view.Shown);
            Assert.IsNull(preview.EndSummary);
            Assert.AreNotSame(table, preview.Table, "a mesa abriu de novo");
            Assert.IsFalse(preview.Table.Complete);
            Assert.IsTrue(input.enabled);
        }
    }
}
