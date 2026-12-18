using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Framework.Reading;
using Glasswright.House;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// C01 · a lata de xelins da loja: a pilha mostra 0, 5, 11 ou 18 moedas pelo saldo, e ativar a lata mostra o
    /// saldo numa legenda. HTML: lataSync e stl.act (CASA-04).
    /// </summary>
    public sealed class HouseTinTests : InputTestFixture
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
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            Assert.IsNotNull(_boot, "cena da casa sem o bootstrap");
            yield return null;
        }

        private CoinTinView Tin => _boot.House.Find(RoomIds.Shop).Station("lata").GetComponent<CoinTinView>();

        private int ActiveCoins()
        {
            var n = 0;
            foreach (var c in Tin.Coins)
                if (c.activeSelf) n++;
            return n;
        }

        [UnityTest]
        public IEnumerator Tin_NewGame_IsEmptyWithEighteenCoinsInThePrefab()
        {
            yield return LoadScene();

            Assert.AreEqual(CoinTin.MaxCoins, Tin.Coins.Count);
            Assert.AreEqual(0, ActiveCoins());
        }

        [UnityTest]
        public IEnumerator Shake_ShowsTheBalanceAndSyncsThePile()
        {
            yield return LoadScene();
            _boot.State.Coins = 75;

            _boot.House.Find(RoomIds.Shop).Station("lata").Activate();
            Assert.AreEqual(11, ActiveCoins(), "75 xelins: a pilha do meio");

            var active = _boot.Reading.Active;
            Assert.IsNotNull(active, "legenda do saldo");
            Assert.AreEqual(ReadingKind.Caption, active.Kind);
            var text = active.Body.GetLocalizedString();
            Assert.AreEqual("<b>75 xelins</b> na lata.", text);

            _boot.State.Coins = 200;
            _boot.SyncTin();
            Assert.AreEqual(18, ActiveCoins());
        }
    }
}
