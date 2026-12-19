using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.House;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// C06 · os lençóis cobrem as estações do começo do jogo e saem quando o jogador as ativa (HTML: NV.makeSheets,
    /// Pf → NV.pullSheet).
    /// </summary>
    public sealed class HouseDustSheetsTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Gamepad>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            Assert.IsNotNull(_boot, "cena da casa sem o bootstrap");
            yield return null;
        }

        private DustSheetView Sheet(string room, string station) =>
            _boot.House.Find(room).Station(station).GetComponent<DustSheetView>();

        private void CoverLikeANewGame()
        {
            foreach (var id in NewGameFactory.CoveredStations) _boot.State.Sheets[id] = 1;
        }

        [UnityTest]
        public IEnumerator NewGame_CoversTheFiveStations_InTheirRooms()
        {
            yield return LoadScene();
            CoverLikeANewGame();

            _boot.Navigation.Enter(RoomIds.Shop);
            _boot.SyncSheets();
            Assert.IsTrue(Sheet(RoomIds.Shop, "vit").Covered, "gramofone");
            Assert.IsTrue(Sheet(RoomIds.Shop, "quadro").Covered, "quadro");
            Assert.IsTrue(Sheet(RoomIds.Shop, "mem").Covered, "memórias");

            _boot.Navigation.Enter(RoomIds.Workshop);
            Assert.IsTrue(Sheet(RoomIds.Workshop, "mesa").Covered, "mesa");
            Assert.IsTrue(Sheet(RoomIds.Workshop, "cav").Covered, "estante de pranchas");
            Assert.IsNull(_boot.House.Find(RoomIds.Workshop).Station("quadro").GetComponent<DustSheetView>(),
                "o quadro de ferramentas não tem lençol");
        }

        [UnityTest]
        public IEnumerator ActivatingACoveredStation_PullsTheSheetInsteadOfItsAction()
        {
            yield return LoadScene();
            CoverLikeANewGame();
            _boot.Navigation.Enter(RoomIds.Workshop);

            _boot.House.Find(RoomIds.Workshop).Station("mesa").Activate();

            Assert.AreEqual(0, _boot.State.Sheets["mesa"], "estado");
            Assert.IsFalse(Sheet(RoomIds.Workshop, "mesa").Covered, "pano");
            Assert.IsTrue(Sheet(RoomIds.Workshop, "cav").Covered, "os outros continuam");
            Assert.AreEqual(RoomIds.Workshop, _boot.Navigation.Current);
        }
    }
}
