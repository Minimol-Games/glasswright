using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Bench.Tools;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D11 · o relógio e o selo de latão na cena da mesa (HTML: h1, o1 e ns): o relógio conta montando, ligar a lupa
    /// marca a ajuda, e completar a mesa do Desafio guarda o selo e põe o aviso dele no canto.
    /// </summary>
    public sealed class BenchTimerAndSealTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Keyboard _keyboard;
        private TablePiecesPreview _preview;
        private TablePieceInput _input;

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
            _preview.ToolLevel = 2;
            _preview.OwnedTools = new[] { BenchToolbar.MagnifierId };
            _preview.WindowId = "V04";
            _preview.Cut = CutKind.Classic;
            _preview.Size = 48;
            yield return null;
            yield return null;
            _input = Object.FindAnyObjectByType<TablePieceInput>();
        }

        [UnityTest]
        public IEnumerator Timer_CountsWhileAssembling_AndTheMagnifierIsAnAid()
        {
            yield return Load();
            var timer = _preview.Timer;
            Assert.IsNotNull(timer);
            var before = timer.Seconds;
            yield return new WaitForSeconds(.3f);
            Assert.Greater(timer.Seconds, before, "HTML: Vs, h1 += A montando");
            Assert.IsTrue(timer.NoHelp);

            Press(_keyboard.lKey);
            yield return null;
            Release(_keyboard.lKey);
            yield return null;
            Assert.IsTrue(_input.MagnifierOn);
            CollectionAssert.AreEqual(new[] { TableTimer.Magnifier }, timer.Aids.ToArray());
            Assert.IsFalse(timer.NoHelp);
        }

        [UnityTest]
        public IEnumerator CompleteOnChallenge_SealsTheWindow_AndShowsTheSealNotice()
        {
            yield return Load();
            _preview.ChallengeTable = true;
            _preview.IntroState.Seals.Remove("V04");
            var table = _preview.Table;
            foreach (var p in table.Pieces) table.PlaceDirect(p);
            yield return null;
            yield return null;
            Assert.IsTrue(table.Complete);
            Assert.AreEqual("classico", _preview.IntroState.Seals["V04"].Cut);
            var counted = _preview.Timer.Seconds;
            var view = Object.FindAnyObjectByType<BenchNoticesView>();
            var text = view.Text("bench.seal", view.Text("glass.name.V04"));
            StringAssert.Contains(view.Text("glass.name.V04"), text);
            Assert.IsFalse(view.ShownTexts.Contains(text), "HTML: o aviso sai 900 ms depois");

            yield return new WaitForSeconds((float)BenchRecords.SealNoticeDelay + .2f);
            Assert.IsTrue(view.ShownTexts.Contains(text));
            Assert.AreEqual(counted, _preview.Timer.Seconds, "HTML: !v.completo, o relógio para");
        }
    }
}
