using System.Collections;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Table;
using Glasswright.UI.Bench;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// D03 · a dica de limpar na cena da mesa (HTML: gw103_dicaLimpar): apertar uma peça limpa que ainda está na
    /// bandeja põe o papel do pano, e o segundo aperto logo em seguida não repete.
    /// </summary>
    public sealed class BenchCleanHintTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        [UnityTest]
        public IEnumerator PressOnATrayPiece_ShowsTheClothNoteOnce()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            preview.ToolIntroOn = false;
            preview.DirtyPieces = 3;
            var view = Object.FindAnyObjectByType<BenchSecretView>();
            for (var k = 0; k < 120 && view.Text("bench.prep.clothFirst") == null; k++) yield return null;
            yield return null;
            yield return null;
            Assert.AreEqual(BenchStage.Prepare, preview.Cleaning.Stage);

            // Uma peça já limpa, ainda na bandeja, apertada fora do retângulo da bandeja (onde o pano não começa): o aperto
            // não pega a peça, mostra a dica.
            var piece = preview.Table.Pieces.First(p => p.InCleaningTray);
            piece.Dirt.CleanAll();
            var press = preview.Cleaning.Press(piece.Position, new double2(300, 900));
            Assert.AreEqual(ClothPress.Hint, press);
            yield return null;
            var text = view.Text("bench.prep.clothFirst");
            CollectionAssert.AreEqual(new[] { text }, view.ShownTexts);

            // O segundo aperto antes de 2,5 s não repete.
            preview.Cleaning.Press(piece.Position, new double2(300, 900));
            yield return null;
            Assert.AreEqual(1, view.ShownTexts.Count(t => t == text));
        }
    }
}
