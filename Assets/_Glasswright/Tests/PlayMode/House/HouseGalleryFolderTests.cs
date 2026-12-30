using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.Flow;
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
    /// E09 · a pasta da galeria: abre pela estante de pranchas, escolhe desenho, corte e tamanho, e leva a prancha à mesa, à
    /// estante ou pedindo o vidro que falta (HTML: T07, NV.pastaVestir, NV.galLevar).
    /// </summary>
    public sealed class HouseGalleryFolderTests : InputTestFixture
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

        private GalleryFolderView Screen => _boot.FolderScreen;

        private GalleryFolderPage Page => Screen.Page;

        private string Caption => _boot.Reading.Active?.Body.GetLocalizedString();

        // E01 a E03 entregues e o V01 clássico de 48 já em Bath, como no HTML de referência.
        private IEnumerator Load(double glass)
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
            s.CurrentOrder = null;
            s.ActiveBoard = null;
            s.BoardRack.Clear();
            GlassFlow.Init(s, _boot.Content);
            s.GlassMode = GlassMode.On;
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, glass);
            foreach (var e in new[] { "E01", "E02", "E03" }) s.Orders[e] = OrderStage.Delivered;
            s.GalleryUnlocked = true;
            s.GallerySold["V01|classico|48"] = 1;
            s.GalleryShownDesigns.Add("V01");
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
        }

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        [UnityTest]
        public IEnumerator NewBoard_OpensTheFolder_AndTakesTheLeadCutToTheBench()
        {
            yield return Load(5);
            _boot.OpenBoards();
            yield return null;
            yield return Tap(_keyboard.enterKey);
            yield return null;
            Assert.IsTrue(Screen.Shown);
            Assert.IsFalse(_boot.BoardsScreen.Shown);
            Assert.AreEqual("Para a Galeria Pembroke", Screen.TextOf("pasta-titulo"));
            StringAssert.StartsWith("“Refazer um desenho", Screen.TextOf("pasta-bilhete"));
            Assert.AreEqual("CORTES · 2 DE 20", Screen.TextOf("pasta-cortes-rotulo"));
            Assert.AreEqual("16 CORTES · NÃO DISPONÍVEL NA DEMO", Screen.TextOf("pasta-tarja"));
            Assert.AreEqual("No jogo completo: 20 cortes e vitrais de até 1.000 peças.", Screen.TextOf("pasta-legenda"));
            CollectionAssert.AreEqual(new[] { "1 combinação em Bath", "inédito em Bath", "inédito em Bath" }, Page.Designs.Select(d => d.Sold));
            CollectionAssert.AreEqual(new[] { "48", "109", "192", "300", "434", "600", "800", "1.000" }, Page.Sizes.Select(x => x.Pieces));
            Assert.AreEqual("A galeria paga 110 xelins", Screen.TextOf("pasta-paga"));
            CollectionAssert.AreEqual(new[] { "Estreia em Bath · 10 xelins a mais" }, Page.Extras);
            Assert.AreEqual("MEIA JANELA · 0,6 M² DE VIDRO", Screen.TextOf("pasta-vidro-cab"));
            Assert.AreEqual("✓ Tem tudo na sua estante.", Screen.TextOf("pasta-situacao"));

            // Do botão aos tamanhos (o 109 em foco), dali ao 300 fechado, e à última linha dos cortes.
            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.rightArrowKey);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual("300 · Abre com mais uma venda em Bath", Screen.TextOf("pasta-tamanho-legenda"));
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual("A galeria paga 110 xelins", Screen.TextOf("pasta-paga"), "o tamanho fechado não muda nada");
            for (var i = 0; i < 4; i++) yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.rightArrowKey);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual("Estrutura primeiro · abre quando a encomenda que ensina este corte for entregue", Screen.TextOf("pasta-legenda"));
            Assert.IsNull(Screen.TextOf("pasta-tarja"), "a dica ocupa o lugar do carimbo");
            yield return Tap(_keyboard.leftArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual("69 peças, fixo neste corte", Screen.TextOf("pasta-fixo"));
            Assert.AreEqual("A galeria paga 120 xelins", Screen.TextOf("pasta-paga"));

            for (var i = 0; i < 4; i++) yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            yield return null;
            Assert.IsFalse(Screen.Shown);
            Assert.AreEqual("chumbo", _boot.State.ActiveBoard.Cut);
            Assert.AreSame(_boot.House.Find(RoomIds.Workshop).Station("mesa"), _boot.Input.Focused);
            Assert.AreEqual("O cartão do desenho está sobre a mesa da oficina. A galeria paga 120 xelins.", Caption);
            Assert.IsNull(_boot.Owner.Top);

            _boot.OpenGalleryTable();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            Assert.AreSame(_boot.State.ActiveBoard, _boot.BenchBoard);
        }

        [UnityTest]
        public IEnumerator MissingGlass_IsOrdered_AndTheBoardWaitsOnTheRack()
        {
            yield return Load(0);
            var s = _boot.State;
            s.Coins = 300;
            _boot.OpenFolder();
            yield return null;
            Assert.IsNull(Screen.TextOf("pasta-levar-texto"), "sem conta na loja não há pedido daqui");
            StringAssert.Contains("A Merrowby Glass Co. vende o vidro", Screen.TextOf("pasta-situacao"));
            yield return Tap(_gamepad.buttonEast);
            yield return null;
            Assert.IsFalse(Screen.Shown);

            s.GlassCoAccount = true;
            s.Day = 1;
            _boot.OpenFolder();
            yield return null;
            StringAssert.IsMatch(@"^Pedir o que falta · \d+ xelins · chega amanhã cedo$", Screen.TextOf("pasta-levar-texto"));
            yield return Tap(_gamepad.buttonSouth);
            yield return null;
            Assert.IsFalse(Screen.Shown);
            Assert.AreEqual(1, s.BoardRack.Count);
            Assert.Less(s.Coins, 300);
            Assert.IsNotNull(s.Glass.Ordered);
            Assert.AreSame(_boot.House.Find(RoomIds.Workshop).Station("cav"), _boot.Input.Focused);
            StringAssert.Contains("O vidro que faltava chega amanhã cedo", Caption);
        }

        [UnityTest]
        public IEnumerator SameBoardTwice_IsRefused_AndEmptyFolderOnlySpeaks()
        {
            yield return Load(5);
            var s = _boot.State;
            new GalleryFolder(s, _boot.Content).Take();
            _boot.OpenFolder();
            yield return null;
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(Screen.Shown);
            StringAssert.StartsWith("Essa prancha já está na estante", Screen.TextOf("pasta-aviso"));
            yield return null;
            Assert.LessOrEqual(Screen.BottomOf("pasta-aviso"), Screen.BottomOf("pasta-moldura"), "o aviso cabe na moldura");
            s.Options[Glasswright.Core.Options.OptionsCatalog.TextSize] = "200";
            for (var i = 0; i < 5; i++) yield return null;
            Assert.LessOrEqual(Screen.BottomOf("pasta-aviso"), Screen.BottomOf("pasta-moldura"), "e com a letra maior");
            yield return Tap(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(Screen.Shown);
            Assert.AreEqual(RoomIds.Workshop, _boot.Navigation.Current, "o Esc não atravessa para a casa");

            foreach (var e in new[] { "E01", "E02", "E03" }) s.Orders[e] = OrderStage.Letter;
            _boot.OpenFolder();
            yield return null;
            Assert.IsFalse(Screen.Shown);
            StringAssert.StartsWith("A pasta ainda está vazia", Caption);
        }
    }
}
