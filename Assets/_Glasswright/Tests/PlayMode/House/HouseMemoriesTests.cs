using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// C16 · a parede de memórias: a estação da loja a abre, a foto sépia reabre a janela em cor e a carta é relida
    /// (HTML: ln("memorias"), NV.memory).
    /// </summary>
    public sealed class HouseMemoriesTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator OpenWall(params string[] delivered)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            yield return null;
            var s = _boot.State;
            s.Sheets.Clear();
            s.Mail.Clear();
            foreach (var id in delivered)
            {
                s.Orders[id] = OrderStage.Delivered;
                s.Wall.Add(new WallItem { IsPhoto = id is "E01" or "E02" or "E05", OrderId = id });
            }
            s.Orders["E06"] = OrderStage.Letter;
            _boot.House.Find(RoomIds.Shop).Station("mem").Activate();
            yield return null;
            Assert.AreEqual(ScreenIds.Memories, _boot.Navigation.Screen);
        }

        private string Caption => _boot.Reading.Active?.Body.GetLocalizedString();

        private void CloseLine()
        {
            var clock = Time.realtimeSinceStartupAsDouble;
            for (var i = 0; i < 3 && _boot.Reading.Active != null; i++) _boot.Reading.Advance(clock += 5);
        }

        private Glasswright.Framework.Picking.Hotspot Slot(int k) => _boot.House.CurrentScreen.Hotspots[k];

        [UnityTest]
        public IEnumerator EmptyWall_ShowsWhatIsStillToCome_AndNothingToClick()
        {
            yield return OpenWall();
            Assert.AreEqual("ainda por chegar", _boot.MemoryWallView.TextOf(0), "efc76b10");
            Assert.AreEqual("ainda por chegar", _boot.MemoryWallView.TextOf(3));
            Assert.AreEqual("Lowhaven · ainda por chegar", _boot.MemoryWallView.TextOf(4), "d1a201a6: a carta da E06 já chegou");
            Slot(0).Activate();
            Assert.AreEqual(ScreenIds.Memories, _boot.Navigation.Screen);
            Assert.IsNull(_boot.Reading.Active);
            StringAssert.StartsWith("Parede vazia", Object.FindAnyObjectByType<CaptionView>().CurrentScreenHint, "9c24923b");
        }

        [UnityTest]
        public IEnumerator Photo_ReopensTheWindowInColour_AndChangesNothing()
        {
            yield return OpenWall("E01", "E05");
            Assert.AreEqual("Padaria da Lucy · abril de 1907", _boot.MemoryWallView.TextOf(0), "be4fed0a");
            Assert.AreEqual("Lembrar em cor", Slot(0).Verb.GetLocalizedString(), "aa94ae4e");
            // Outra encomenda em curso continua como estava.
            _boot.State.CurrentOrder = "E02";
            _boot.State.Panels = PanelsLocation.Cart;
            var day = _boot.State.Day;

            Slot(1).Activate();
            yield return null;
            Assert.AreEqual(ScreenIds.Install, _boot.Navigation.Screen);
            Assert.AreEqual("capela", _boot.VisitRoom.Id, "a encomenda da foto, e não a em curso");
            Assert.IsTrue(_boot.Installing.IsMemory);
            Assert.IsTrue(_boot.InstallView.Reveal.gameObject.activeInHierarchy, "a janela já acesa");
            StringAssert.StartsWith("“No dia da festa", Caption, "HTML: VIS.E05.mem (1ff863dd)");
            CloseLine();
            Assert.AreEqual("Voltar às memórias", _boot.InstallView.AnywhereSpot.Verb.GetLocalizedString(), "f8529e0d");

            _boot.InstallView.AnywhereSpot.Activate();
            yield return null;
            Assert.AreEqual(ScreenIds.Memories, _boot.Navigation.Screen);
            Assert.AreEqual(day, _boot.State.Day, "a memória não vira o dia");
            Assert.AreEqual("E02", _boot.State.CurrentOrder);
            Assert.AreEqual(PanelsLocation.Cart, _boot.State.Panels);
            Assert.AreEqual(2, _boot.State.Wall.Count);
        }

        [UnityTest]
        public IEnumerator Back_FromTheMemory_GoesToTheWall_ThenToTheShop()
        {
            yield return OpenWall("E01");
            Slot(0).Activate();
            yield return null;
            CloseLine();
            _boot.GoBack();
            Assert.AreEqual(ScreenIds.Memories, _boot.Navigation.Screen, "HTML: n.backTo = \"memorias\"");
            yield return null;
            _boot.GoBack();
            Assert.IsNull(_boot.Navigation.Screen);
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current);
        }

        [UnityTest]
        public IEnumerator Letter_IsReadAgainOnTheWall()
        {
            yield return OpenWall("E03");
            StringAssert.StartsWith("Brackenford,|Vitralista, escrevo assim que a caixa chegou", _boot.MemoryWallView.TextOf(3));
            Assert.AreEqual("Ler a carta", Slot(3).Verb.GetLocalizedString(), "ce719c84");
            Slot(3).Activate();
            StringAssert.StartsWith("<i>“Vitralista, escrevo assim que a caixa chegou", Caption);
            StringAssert.EndsWith("— Agatha Penrose", Caption);
        }
    }
}
