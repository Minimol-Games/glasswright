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
            Assert.AreEqual("ainda por chegar", _boot.WallPapers.TextOf(0), "efc76b10");
            Assert.AreEqual("ainda por chegar", _boot.WallPapers.TextOf(3));
            Assert.AreEqual("Lowhaven · ainda por chegar", _boot.WallPapers.TextOf(4), "d1a201a6: a carta da E06 já chegou");
            Slot(0).Activate();
            Assert.AreEqual(ScreenIds.Memories, _boot.Navigation.Screen);
            Assert.IsNull(_boot.Reading.Active);
            StringAssert.StartsWith("Parede vazia", Object.FindAnyObjectByType<CaptionView>().CurrentScreenHint, "9c24923b");
        }

        [UnityTest]
        public IEnumerator Photo_ReopensTheWindowInColour_AndChangesNothing()
        {
            yield return OpenWall("E01", "E05");
            Assert.AreEqual("Padaria da Lucy · abril de 1907", _boot.WallPapers.TextOf(0), "be4fed0a");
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
        public IEnumerator Plate_IsSeenAgainstTheLight_AndBack()
        {
            yield return OpenWall("E01");
            var camera = Camera.main.transform;
            var whole = camera.position;
            Assert.AreEqual("Ver a placa Autochrome contra a luz", _boot.Wall.PlateSpot.Verb.GetLocalizedString(), "d7a99340");
            _boot.Wall.PlateSpot.Activate();
            Assert.AreEqual(1.5f, Vector3.Dot(_boot.House.CurrentScreen.transform.position - camera.position, Vector3.forward), 1e-3f);
            StringAssert.StartsWith("<b>Autochrome, 1907.</b>", Caption, "23313e81");
            Assert.AreEqual("A única fotografia em cor da casa", Object.FindAnyObjectByType<CaptionView>().CurrentScreenHint, "09d81c85");
            Assert.AreSame(_boot.Wall.AnywhereSpot, _boot.Input.Focused);
            _boot.Wall.AnywhereSpot.Activate();
            Assert.AreEqual(whole, camera.position);
            Assert.IsNull(_boot.Reading.Active);
        }

        [UnityTest]
        public IEnumerator MapPin_OfADeliveredWindow_OpensTheWallOnItsPhoto_ThenStepsBack()
        {
            yield return OpenWall("E01", "E02");
            var camera = Camera.main.transform;
            var whole = camera.position;
            _boot.GoBack();
            _boot.Navigation.Enter(RoomIds.Yard);
            _boot.Navigation.OpenScreen(ScreenIds.Map);
            yield return null;
            _boot.TapMapPin("E02");
            Assert.AreEqual(ScreenIds.Map, _boot.Navigation.Screen, "a legenda primeiro");
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.AreEqual(ScreenIds.Memories, _boot.Navigation.Screen, "HTML: 0,9 s depois");
            Assert.AreSame(Slot(1), _boot.Input.Focused);
            Assert.AreEqual(Slot(1).transform.position.x, camera.position.x, 1e-3f, "a foto da casa dos Ellery");
            Assert.AreEqual("<b>Casa dos Ellery</b> · abril de 1907. A foto é sépia; a lembrança tem cor.", Caption, "69b0b06e");
            yield return new WaitForSecondsRealtime(2.8f);
            Assert.AreEqual(whole, camera.position, "recua para a parede inteira");
            _boot.GoBack();
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current, "HTML: n.room || \"frente\"");
        }

        [UnityTest]
        public IEnumerator Letter_IsReadAgainOnTheWall()
        {
            yield return OpenWall("E03");
            StringAssert.StartsWith("Brackenford,|Vitralista, escrevo assim que a caixa chegou", _boot.WallPapers.TextOf(3));
            Assert.AreEqual("Ler a carta", Slot(3).Verb.GetLocalizedString(), "ce719c84");
            Slot(3).Activate();
            StringAssert.StartsWith("<i>“Vitralista, escrevo assim que a caixa chegou", Caption);
            StringAssert.EndsWith("— Agatha Penrose", Caption);
        }
    }
}
