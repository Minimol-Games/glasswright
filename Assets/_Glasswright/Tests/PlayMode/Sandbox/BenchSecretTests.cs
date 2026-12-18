using System.Collections;
using System.Linq;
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
    /// D11 · o segredo na cena da mesa (HTML: us e ps; prefab Hud_BenchSecret): segurar contra a luz a peça da chave do
    /// V04 por ,45 s acha o segredo, guarda no estado e põe o papel do achado na tela.
    /// </summary>
    public sealed class BenchSecretTests : InputTestFixture
    {
        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        [UnityTest]
        public IEnumerator CloseUpOnTheKeyPiece_FindsTheSecret_AndShowsThePaper()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            preview.DirtyPieces = 0;
            preview.ToolIntroOn = false;
            preview.WindowId = "V04";
            preview.Cut = CutKind.Classic;
            preview.Size = 48;
            yield return null;
            yield return null;
            var view = Object.FindAnyObjectByType<BenchSecretView>();
            Assert.IsNotNull(view, "cena sem o segredo da mesa");
            var input = Object.FindAnyObjectByType<TablePieceInput>();
            yield return new WaitForSeconds(.4f);
            var table = preview.Table;
            table.FinishMotion();
            var secret = preview.Secret;
            Assert.IsTrue(secret.Active);
            preview.IntroState.Secrets.Remove("V04");

            input.CloseUp.Press(table, secret.Piece.Placed ? null : secret.Piece,
                secret.Piece.Placed ? secret.Piece.Target : (Unity.Mathematics.double2?)null, true, false);
            Assert.AreSame(secret.Piece, input.CloseUp.Piece);
            yield return new WaitForSeconds((float)TableSecret.LightSeconds + .2f);

            Assert.IsTrue(secret.Found);
            var record = preview.IntroState.Secrets["V04"];
            Assert.AreEqual("chave", record.Motif);
            Assert.AreEqual("luz", record.How);
            Assert.AreEqual("classico", record.Cut);
            var text = view.Text("bench.secret.found", view.Text("bench.secret.motif.chave"));
            CollectionAssert.AreEqual(new[] { text }, view.ShownTexts.ToArray());
            input.CloseUp.Release(false);
        }
    }
}
