using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.Counter;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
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
using UnityEngine.UIElements;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// E02 · o balcão da Merrowby Glass Co.: abre pelo mapa, mostra o que a encomenda pede, anota, cobra pela sineta e
    /// volta ao mapa (HTML: SCR.loja).
    /// </summary>
    public sealed class HouseGlassCoTests : InputTestFixture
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

        private GlassCoView Shop => _boot.GlassCo;

        private GlassCoPage Page => _boot.GlassCo.Page;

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

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        /// <summary>A capela da Irene aceita sem vidro (rubis 0,2, âmbares 0,3 e azuis 0,2), e a ida à loja pelo mapa.</summary>
        private IEnumerator EnterTheShop(int coins, string language = "pt-BR", bool withOrder = true)
        {
            yield return LoadScene();
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(language);
            var s = _boot.State;
            s.Sheets.Clear();
            s.Day = 5;
            s.Coins = coins;
            s.Mail.Clear();
            s.Pending.Clear();
            s.OrderBook.Clear();
            s.OwnedTools.Clear();
            s.Package.Clear();
            foreach (var id in new[] { "E01", "E02", "E03" }) s.Orders[id] = OrderStage.Delivered;
            s.Orders["E05"] = OrderStage.Accepted;
            s.CurrentOrder = "E05";
            s.Accepted = true;
            s.Measured = false;
            s.Built = false;
            s.Panels = PanelsLocation.None;
            s.GalleryUnlocked = true;
            s.Glass ??= new GlassState();
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            s.Glass.Ordered = null;
            s.Glass.Cargo = null;
            s.Glass.Guarded.Clear();
            s.Glass.AcceptedWithoutGlass = "E05";
            if (!withOrder)
            {
                s.Orders["E05"] = OrderStage.NotArrived;
                s.CurrentOrder = null;
                s.Accepted = false;
                s.Glass.AcceptedWithoutGlass = null;
            }
            _boot.House.Find(RoomIds.Shop).Station("porta").Activate();
            yield return null;
            Assert.AreEqual(ScreenIds.Map, _boot.Navigation.Screen);
            _boot.TapMapPin(TownMap.GlassCo);
            yield return null;
            Assert.IsTrue(Shop.Shown, "HTML: o alfinete da Glass Co. abre a loja");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Open_ShowsWhatTheWindowNeeds_OnRackListAndTray()
        {
            yield return EnterTheShop(900);
            Assert.AreEqual("Merrowby Glass Co.", Shop.TextOf("loja-titulo"));
            Assert.AreEqual("900", Shop.TextOf("loja-moedas"));
            CollectionAssert.AreEqual(new[] { "Rubis|levar 0,2 m²|3", "Âmbares|levar 0,3 m²|3", "Verdes||2", "Azuis|levar 0,2 m²|4", "Claros||2" },
                Page.Bays.Select(b => b.Name + "|" + b.Note + "|" + b.Sheets.Count));
            Assert.AreEqual("Para a janela de Irene:", Shop.TextOf("loja-lista-titulo"));
            CollectionAssert.AreEqual(new[] { "Rubis 0,2 m²|levar 0,2", "Âmbares 0,3 m²|levar 0,3", "Azuis 0,2 m²|levar 0,2" },
                Page.List.Select(r => r.Name + "|" + r.Amount));
            Assert.AreEqual("Falta anotar 3 cores: 53 xelins.", Shop.TextOf("loja-lista-pe"));

            Assert.AreEqual("Rubi catedral", Shop.TextOf("loja-peca-nome"));
            Assert.AreEqual("FAMÍLIA DOS RUBIS · 100 XELINS O M²", Shop.TextOf("loja-peca-cab"));
            Assert.AreEqual("A janela de Irene pede 0,2 m² de rubis. Faltam 0,2 m².", Shop.TextOf("loja-peca-nota"));
            Assert.AreEqual("0,2 m² · 20 xelins", Shop.TextOf("loja-peca-total"));
            Assert.AreEqual(5, Page.Drawers.Count);
            Assert.AreEqual("60 xelins", Page.Drawers[0].Status);
            Assert.IsFalse(Page.BellEnabled);
            Assert.AreEqual("anote algo primeiro", Shop.TextOf("loja-sineta-nota"));
        }

        [UnityTest]
        public IEnumerator Speech_NeverCoversTheGlassList([Values("pt-BR", "en", "es")] string language)
        {
            yield return EnterTheShop(900, language, false);
            yield return null;
            var root = Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None)
                .Select(d => d.rootVisualElement?.Q("loja-fala")).First(e => e != null).parent;
            var rows = root.Q("loja-lista-linhas");
            var speech = root.Q("loja-fala");
            Assert.AreEqual(5, rows.childCount);
            Assert.Greater(rows.worldBound.height, 0);
            Assert.LessOrEqual(rows[4].worldBound.yMax, speech.worldBound.yMin + 0.5f, "a última cor aparece inteira");
            Assert.LessOrEqual(speech.worldBound.yMax, root.Q("loja-balcao").worldBound.yMin, "sem encostar no balcão");
        }

        [UnityTest]
        public IEnumerator Hale_Blinks_WhileHeWaits()
        {
            yield return EnterTheShop(900);
            var open = Shop.HaleHead;
            Assert.IsNotNull(open);
            var until = Time.realtimeSinceStartupAsDouble + 5;
            while (Shop.HaleHead == open && Time.realtimeSinceStartupAsDouble < until) yield return null;
            StringAssert.EndsWith("_Blink", Shop.HaleHead.name, "HTML: GWRET.monta, de 1,5 a 4 s");
            until = Time.realtimeSinceStartupAsDouble + 1;
            while (Shop.HaleHead != open && Time.realtimeSinceStartupAsDouble < until) yield return null;
            Assert.AreEqual(open, Shop.HaleHead, "e abre os olhos");
        }

        [UnityTest]
        public IEnumerator AddAndRing_PaysAndShowsTheReceipt_ThenGoesBackToTheMap()
        {
            yield return EnterTheShop(900);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual("no pedido", Page.Bays[0].Note);
            Assert.IsTrue(Page.List[0].Done);
            Assert.AreEqual("Rubi catedral|0,2 m²|20 xelins", Page.Book.Select(r => r.Name + "|" + r.Amount + "|" + r.Price).Single());
            Assert.AreEqual("fechar o pedido · 20 xelins", Shop.TextOf("loja-sineta-nota"));
            Assert.AreEqual("Vidro: amanhã cedo, no seu pátio.", Shop.TextOf("loja-livro-nota"));

            yield return Tap(_keyboard.pKey);
            Assert.AreEqual(880, _boot.State.Coins);
            Assert.AreEqual(0.2, _boot.State.Glass.Ordered.Get("rb"), 1e-9);
            Assert.AreEqual("Rubi catedral, 0,2 m²", _boot.LedgerText(_boot.State.Ledger.Last()));
            Assert.AreEqual("PAGO", Shop.TextOf("loja-carimbo"));
            Assert.AreEqual("LIVRO DE PEDIDOS · 9 DE ABRIL DE 1907", Shop.TextOf("loja-livro-cab"));
            Assert.AreEqual("Rubi catedral, 0,2 m²", Shop.TextOf("loja-recibo-itens"));
            Assert.IsNull(Shop.TextOf("loja-recibo-ferramentas"), "só vidro no pedido");

            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(Shop.Shown);
            Assert.AreEqual(ScreenIds.Map, _boot.Navigation.Screen, "HTML: backTo mapa");
            Assert.AreEqual(TownMap.GlassCo, _boot.State.LastDestination);
        }

        [UnityTest]
        public IEnumerator Leave_WithLinesNoted_AsksFirst_AndTheNotebookRemembersThem()
        {
            yield return EnterTheShop(900);
            yield return Tap(_keyboard.enterKey);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(Shop.Shown);
            Assert.AreEqual("Sair sem fechar o pedido?", Shop.TextOf("loja-pergunta-titulo"));
            Assert.AreEqual("Fechar o pedido · 20 xelins", Shop.TextOf("loja-pagar-texto"));
            yield return Tap(_keyboard.escapeKey);
            Assert.IsNull(Shop.TextOf("loja-pergunta-titulo"), "Esc: continua na loja");

            yield return Tap(_keyboard.escapeKey);
            yield return Tap(_keyboard.rightArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(Shop.Shown);
            Assert.AreEqual(900, _boot.State.Coins, "nada foi pago");
            Assert.AreEqual(1, _boot.State.OrderBook.Count);
            yield return null;
            _boot.OpenNotebook();
            yield return null;
            StringAssert.Contains("anotado no livro do Sr. Hale", string.Join("\n", _boot.Notebook.Today.Glass.Select(r => r.Status)));
        }

        [UnityTest]
        public IEnumerator ShortOfCoins_PointsToTheBathFolder()
        {
            yield return EnterTheShop(5);
            Assert.IsFalse(Page.TrayEnabled);
            Assert.AreEqual("Faltam 15 xelins", Shop.TextOf("loja-por-texto"));
            _boot.State.OrderBook.Add(new OrderBookLine { Sheet = GlassSheets.Rack[0], SquareMeters = 0.2 });
            yield return Tap(_keyboard.tabKey);
            Assert.AreEqual(CounterLevel.Book, _boot.Counter.Level);
            Assert.AreEqual("A galeria de Bath compra o que você produzir.", Shop.TextOf("loja-galeria-texto"));
            yield return Tap(_keyboard.mKey);
            Assert.IsFalse(Shop.Shown);
            Assert.AreEqual(RoomIds.Workshop, _boot.Navigation.Current, "HTML: mostrarPasta → a pasta, na oficina");
        }

        [UnityTest]
        public IEnumerator Gamepad_BuysATool_AndTheCashBookNamesIt()
        {
            yield return EnterTheShop(900);
            StringAssert.Contains("Enter pôr no pedido", Shop.HintText);
            _boot.Counter.ChooseTool(1);
            yield return Tap(_gamepad.buttonSouth);
            Assert.AreEqual("Lupa", Shop.TextOf("loja-peca-nome"));
            Assert.AreEqual("Riscar do pedido", Shop.TextOf("loja-por-texto"));
            StringAssert.StartsWith("A", Shop.TextOf("loja-por-tecla"));
            yield return Tap(_gamepad.buttonNorth);
            Assert.AreEqual(820, _boot.State.Coins);
            CollectionAssert.Contains(_boot.State.Package, "L04");
            Assert.AreEqual("Paga · chega amanhã", Shop.TextOf("loja-por-texto"));
            var line = _boot.State.Ledger.Last();
            Assert.AreEqual(LedgerReason.Tool, line.Reason);
            Assert.AreEqual("Lupa", _boot.LedgerText(line));
        }
    }
}
