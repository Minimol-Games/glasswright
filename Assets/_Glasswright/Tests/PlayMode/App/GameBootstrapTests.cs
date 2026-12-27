using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Glasswright.App;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Persistence;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.App
{
    /// <summary>
    /// A11 · o jogo entra pela cena Boot: o jogo novo abre com a chegada, a casa grava sozinha e abrir de novo continua
    /// de onde parou (HTML: NV.load, NV.enterHouse, NV.save). O save fica na memória, nunca no de quem joga.
    /// </summary>
    public sealed class GameBootstrapTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Boot.unity";

        private MemoryStore _store;
        private HouseBootstrap _boot;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _store = new MemoryStore();
            GameBootstrap.ResetStatics();
            GameBootstrap.OpenStore = () => Task.FromResult<ISaveStore>(_store);
        }

        public override void TearDown()
        {
            // A casa aberta pelos outros testes começa sem partida.
            GameBootstrap.ResetStatics();
            base.TearDown();
        }

        private IEnumerator Boot()
        {
            _boot = null;
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            for (var i = 0; i < 600 && _boot == null; i++)
            {
                yield return null;
                _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            }
            Assert.IsNotNull(_boot, "a Boot não abriu a casa");
            yield return null;
        }

        [UnityTest]
        public IEnumerator NewGame_ShowsTheArrival_AndSavesByItself()
        {
            yield return Boot();

            Assert.AreEqual(1, _boot.State.Mail.Count, "a carta da Ada");
            Assert.IsTrue(_boot.DayCardScreen.Shown, "HTML: NV.dayCard(…, NV.dataTxt(1).longo)");
            Assert.AreEqual("3", _boot.DayCardScreen.NumberText);
            yield return new WaitForSecondsRealtime(0.4f);
            _boot.DayCardScreen.Press();
            yield return null;
            StringAssert.StartsWith("A oficina da Ada, debaixo dos len\u00E7\u00F3is.",
                _boot.Reading.Active?.Body.GetLocalizedString());
            Assert.Greater(_store.Writes, 0, "a chegada já fica gravada");
        }

        [UnityTest]
        public IEnumerator SecondBoot_ContinuesTheGame_WithoutTheArrival()
        {
            yield return Boot();
            yield return new WaitForSecondsRealtime(0.4f);
            _boot.DayCardScreen.Press();
            _boot.State.Mail.Clear();
            _boot.State.Coins = 37;
            yield return null;
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;

            yield return Boot();

            Assert.AreEqual(37, _boot.State.Coins);
            Assert.AreEqual(0, _boot.State.Mail.Count);
            Assert.IsTrue(_boot.State.VisitedRooms.Contains(RoomIds.Workshop));
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current, "HTML: o jogo recomeça na loja");
            Assert.IsFalse(_boot.DayCardScreen.Shown, "a chegada é só do jogo novo");
        }

        [UnityTest]
        public IEnumerator Options_AnotherLanguage_ReloadsTheHouseWithTheSameGame()
        {
            yield return Boot();
            yield return new WaitForSecondsRealtime(0.4f);
            _boot.DayCardScreen.Press();
            yield return null;
            _boot.State.Coins = 37;
            var first = _boot;
            _boot.OpenOptions();
            var view = _boot.OptionsScreen;
            for (var i = 0; i < 6 && view.Page.Rows[0].Values[0] != "Portugu\u00EAs"; i++)
            {
                Press(Keyboard.current.qKey);
                yield return null;
                Release(Keyboard.current.qKey);
                yield return null;
            }
            Press(Keyboard.current.rightArrowKey);
            yield return null;
            Release(Keyboard.current.rightArrowKey);
            Assert.AreEqual("Options", view.Page.Title, "a tela muda na hora");
            Press(Keyboard.current.escapeKey);
            yield return null;
            Release(Keyboard.current.escapeKey);
            for (var i = 0; i < 300 && (_boot == null || _boot == first); i++)
            {
                yield return null;
                _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            }

            Assert.AreNotSame(first, _boot, "HTML: location.replace");
            yield return null;
            Assert.AreEqual(37, _boot.State.Coins);
            Assert.AreEqual("Pause", _boot.Status.PauseText);
            Assert.IsFalse(_boot.DayCardScreen.Shown, "a chegada não volta");
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
        }

        [UnityTest]
        public IEnumerator OpenBench_SaveNow_KeepsTheTableForTheNextBoot()
        {
            yield return Boot();
            yield return new WaitForSecondsRealtime(0.4f);
            _boot.DayCardScreen.Press();
            yield return null;
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.Accepted = s.Measured = true;
            s.CurrentOrder = "E01";
            s.Orders["E01"] = OrderStage.Measured;
            s.Panels = PanelsLocation.None;
            s.BenchOrders["E01"].CutDone = true;
            _boot.Navigation.Enter(RoomIds.Workshop);
            _boot.OpenBench();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            Assert.IsTrue(_boot.BenchOpen);
            yield return null;
            yield return null;

            var saving = _boot.SaveNow(); // HTML: visibilitychange, pagehide
            while (!saving.IsCompleted) yield return null;
            yield return Boot();

            Assert.IsNotNull(_boot.State.BenchOrders["E01"].Table, "a mesa aberta foi para o save");
            Assert.Greater(_boot.State.BenchOrders["E01"].Table.Pieces.Count, 0);
        }

        private sealed class MemoryStore : ISaveStore
        {
            private readonly Dictionary<string, byte[]> _slots = new Dictionary<string, byte[]>();

            public int Writes { get; private set; }

            public Task<bool> Exists(string slot) => Task.FromResult(_slots.ContainsKey(slot));

            public Task<byte[]> Read(string slot) => Task.FromResult(_slots[slot]);

            public Task Write(string slot, byte[] data)
            {
                _slots[slot] = data;
                Writes++;
                return Task.CompletedTask;
            }

            public Task Delete(string slot)
            {
                _slots.Remove(slot);
                return Task.CompletedTask;
            }
        }
    }
}
