using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.UI.Paper;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// E04 · o catálogo de discos por correspondência: abre pela revista em cima do gabinete, anota no cupom, manda pelo
    /// correio, toca o que já é da casa e volta ao gramofone (HTML: SCR.discos).
    /// </summary>
    public sealed class HouseRecordCatalogueTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Keyboard _keyboard;
        private Gamepad _gamepad;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
        }

        private RecordCatalogueView Screen => _boot.CatalogueScreen;

        private CataloguePage Page => Screen.Page;

        private IEnumerator OpenIt(int coins, params string[] owned)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            yield return null;
            _boot.State.Sheets.Clear();
            _boot.State.Mail.Clear();
            _boot.State.Coins = coins;
            foreach (var id in owned) _boot.State.OwnedRecords.Add(id);
            _boot.House.Find(RoomIds.Shop).Station("vit").Activate();
            yield return null;
            var clock = Time.realtimeSinceStartupAsDouble;
            for (var i = 0; i < 3 && _boot.Reading.Active != null; i++) _boot.Reading.Advance(clock += 5);
            var magazine = _boot.Gramophone.CatalogueSpot;
            Assert.AreEqual("Folhear o catálogo", magazine.Verb.GetLocalizedString(), "26719f88");
            _boot.Input.Focus(magazine);
            Assert.AreEqual(magazine, _boot.Input.Focused, "a revista está entre os pontos da tela");
            magazine.Activate();
            yield return null;
            Assert.IsTrue(Screen.Shown);
        }

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Open_ShowsTheFirstPageAndAnEmptyCoupon()
        {
            yield return OpenIt(60);
            Assert.AreEqual("Catálogo de Primavera, 1907", Screen.TextOf("disco-capa-titulo"));
            Assert.AreEqual("SEUS DISCOS · 0 DE 12", Screen.TextOf("disco-gabinete-cab"));
            Assert.AreEqual("Tocando: <b>Manhã na Oficina</b> · piano solo", Screen.TextOf("disco-tocando"));
            CollectionAssert.AreEqual(new[] { "1|Valsa das Sete|15 xelins|", "2|Os Pássaros da Manhã|15 xelins|", "3|Noturno em Ré|20 xelins|" },
                Page.Rows.Take(3).Select(r => $"{r.Number}|{r.Title}|{r.Price}|{r.Stamp?.Text}"));
            Assert.AreEqual("Não disponível na demo", Page.Rows[3].Stamp.Text);
            Assert.AreEqual(13, Page.Slots.Count);
            Assert.AreEqual("Nenhum disco anotado. Cabem três por cupom.", Screen.TextOf("disco-cupom-vazio"));
            Assert.IsFalse(Page.SendEnabled);
        }

        [UnityTest]
        public IEnumerator NoteTwoAndPost_PaysMarksTheSlotsAndTheCashBookNamesThem()
        {
            yield return OpenIt(60);
            yield return Tap(_keyboard.enterKey);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual("Riscar do cupom", Screen.TextOf("disco-anotar-texto"));
            CollectionAssert.AreEqual(new[] { "Valsa das Sete|15 xelins", "Os Pássaros da Manhã|15 xelins" },
                Page.Coupon.Select(c => c.Title + "|" + c.Price));
            Assert.AreEqual("Soma · 30 xelins", Screen.TextOf("disco-soma"));
            Assert.AreEqual("Fica na lata · 30 xelins", Screen.TextOf("disco-fica"));

            yield return Tap(_keyboard.pKey);
            Assert.AreEqual(30, _boot.State.Coins);
            Assert.AreEqual("POSTADO · 3 DE ABRIL", Screen.TextOf("disco-canhoto-carimbo"));
            Assert.AreEqual("Valsa das Sete, Os Pássaros da Manhã. Vale postal de <b>30 xelins</b>, tirado da lata.", Screen.TextOf("disco-canhoto-corpo"));
            Assert.AreEqual("Disco “Valsa das Sete”, Disco “Os Pássaros da Manhã”", _boot.LedgerText(_boot.State.Ledger.Last()));

            yield return Tap(_keyboard.enterKey);
            Assert.IsNull(Screen.TextOf("disco-canhoto-carimbo"));
            Assert.AreEqual("Pedido · chega 5 de abril", Page.Rows[0].Stamp.Text);
            Assert.AreEqual("CHEGA 5 DE ABRIL", Screen.TextOf("disco-etiqueta-quando"));

            yield return Tap(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(Screen.Shown);
            Assert.AreEqual(ScreenIds.Gramophone, _boot.Navigation.Screen, "volta ao gramofone, não à loja");
            Assert.AreEqual(_boot.Gramophone.CatalogueSpot, _boot.Input.Focused);
            Assert.AreEqual("a caminho|Valsa das\nSete|5 de abril", _boot.GramophonePapers.TextOf(1));
        }

        [UnityTest]
        public IEnumerator ShortOfCoins_SaysHowManyAreMissing()
        {
            yield return OpenIt(5);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual("Faltam 10 xelins", Screen.TextOf("disco-enviar-texto"));
            Assert.IsFalse(Page.SendEnabled);
            Assert.IsNull(Page.GalleryButton, "a galeria ainda não abriu");
            yield return Tap(_keyboard.pKey);
            Assert.AreEqual(5, _boot.State.Coins);

            yield return Tap(_keyboard.escapeKey);
            yield return null;
            _boot.State.Orders["E01"] = OrderStage.Delivered;
            _boot.State.GalleryUnlocked = true;
            _boot.OpenCatalogue("padaria");
            yield return null;
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual("Mostrar a pasta", Screen.TextOf("disco-galeria-texto"));
            yield return Tap(_keyboard.mKey);
            Assert.IsFalse(Screen.Shown);
            Assert.AreEqual(RoomIds.Workshop, _boot.Navigation.Current, "HTML: mostrarPasta");
        }

        [UnityTest]
        public IEnumerator Gamepad_PlaysAnOwnedRecordFromTheCabinet()
        {
            yield return OpenIt(60, "padaria");
            yield return Tap(_gamepad.buttonWest);
            Assert.IsTrue(_boot.Catalogue.OnCabinet);
            Assert.AreEqual("Pôr para tocar: Valsa das Sete", Screen.TextOf("disco-gabinete-nota"));
            StringAssert.StartsWith("B", Screen.TextOf("disco-fechar-tecla"));
            yield return Tap(_gamepad.buttonSouth);
            Assert.AreEqual("padaria", _boot.State.RecordOnPlatter);
            Assert.AreEqual("Tocando: <b>Valsa das Sete</b> · piano e violino", Screen.TextOf("disco-tocando"));
            yield return Tap(_gamepad.buttonEast);
            yield return null;
            Assert.IsFalse(Screen.Shown);
            Assert.AreEqual("Tocando: <b>Valsa das Sete</b>.", _boot.Reading.Active?.Body.GetLocalizedString());
        }
    }
}
