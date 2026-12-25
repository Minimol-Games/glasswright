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
    /// E07 · o caderno da oficina: a estação e a tecla Y abrem a página Hoje; o passo, a lista de vidro e a folha da
    /// direita dizem o mesmo que o HTML (Golden/notebook.json, índice 121); Enter leva ao lugar do passo; o vidro pode
    /// ser pedido dali; Esc fecha e deixa o foco no caderno.
    /// </summary>
    public sealed class HouseNotebookTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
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

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        // A capela da Irene aceita sem vidro, com a estante vazia (golden, índice 121).
        private void MissingGlass(int coins)
        {
            var s = _boot.State;
            s.Day = 5;
            s.Coins = coins;
            s.Mail.Clear();
            s.Pending.Clear();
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
        }

        private NotebookView Notebook => _boot.Notebook;

        [UnityTest]
        public IEnumerator KeyY_OpensToday_WithTheTextsOfTheHtml()
        {
            yield return LoadScene();
            MissingGlass(0);
            yield return Tap(_keyboard.yKey);
            Assert.IsTrue(Notebook.Shown, "HTML: Y na loja abre o caderno");

            Assert.AreEqual("Caderno da oficina", Notebook.TextOf("cad-titulo"));
            Assert.AreEqual("TERÇA-FEIRA, 9 DE ABRIL DE 1907", Notebook.TextOf("cad-data"));
            Assert.AreEqual("A CAPELA DE MERROWBY · IRENE PASCOE", Notebook.TextOf("cad-encomenda"));
            Assert.AreEqual("Ganhar xelins na pasta da galeria", Notebook.TextOf("cad-passo"));
            Assert.AreEqual("Onde: pasta da galeria, na oficina", Notebook.TextOf("cad-onde"));
            Assert.AreEqual("Abrir a pasta de Bath", Notebook.TextOf("cad-ir-texto"));
            Assert.IsNull(Notebook.TextOf("cad-detalhe"), "com botão, sem o texto longo");

            var page = Notebook.Today;
            Assert.AreEqual("Lista para a Glass Co.", page.GlassHeading);
            CollectionAssert.AreEqual(new[]
            {
                "Rubis|0,2 m²|<b>levar 0,2 m²</b> · 20 xelins",
                "Âmbares|0,3 m²|<b>levar 0,3 m²</b> · 21 xelins",
                "Azuis|0,2 m²|<b>levar 0,2 m²</b> · 12 xelins",
            }, page.Glass.Select(r => r.Name + "|" + r.Amount + "|" + r.Status).ToArray());
            Assert.AreEqual("Falta levar: 53 xelins de vidro. Na lata: 0 xelins. A galeria de Bath compra o que você produzir.",
                page.GlassNote);
            Assert.AreEqual("SEM NADA PARA FAZER?", Notebook.TextOf("cad-pe-cab"));

            Assert.AreEqual("Nenhuma compra a caminho.", Notebook.TextOf("cad-caminho-vazio"));
            Assert.AreEqual(1, page.Orders.Count);
            Assert.AreEqual("A capela de Merrowby", page.Orders[0].Title);
            Assert.AreEqual("Irene Pascoe · passo 2 de 8 · Medida", page.Orders[0].Line);
            Assert.AreEqual("95 xelins", page.Orders[0].Right);
            Assert.AreEqual("0 xelins", Notebook.TextOf("cad-saldo"));
            Assert.AreEqual("· Irene paga 95 xelins na entrega.", Notebook.TextOf("cad-saldo-texto").Trim());
            StringAssert.EndsWith("Esc fechar", Notebook.HintText);
        }

        [UnityTest]
        public IEnumerator Enter_TakesToTheStep_AndEscLeavesTheFocusOnTheNotebook()
        {
            yield return LoadScene();
            MissingGlass(0);
            _boot.House.Find(RoomIds.Shop).Station("cad").Activate();
            Assert.IsTrue(Notebook.Shown, "HTML: a estação cad abre o caderno");
            yield return null;
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(Notebook.Shown);
            yield return null;
            Assert.IsNull(_boot.Owner.Top);
            Assert.IsFalse(_boot.Pause.Shown, "o Esc que fechou não abre a pausa");
            Assert.AreSame(_boot.House.Find(RoomIds.Shop).Station("cad"), _boot.Input.Focused);

            _boot.OpenNotebook();
            yield return null;
            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(Notebook.Shown);
            Assert.AreEqual(RoomIds.Workshop, _boot.Navigation.Current, "a pasta da galeria fica na oficina");
            Assert.AreSame(_boot.House.Find(RoomIds.Workshop).Station("cav"), _boot.Input.Focused);
        }

        [UnityTest]
        public IEnumerator OrderGlassHere_PaysAndShowsTheGlassOnTheWay()
        {
            yield return LoadScene();
            MissingGlass(67); // o pedido arredonda cada cor a 0,2 m² para cima: 60, não os 53 do balcão
            _boot.State.Measured = true;
            _boot.State.GlassCoAccount = true;
            _boot.OpenNotebook();
            Assert.AreEqual("Pedir o vidro · 60 xelins", Notebook.TextOf("cad-ir-texto"));
            Assert.AreEqual("Onde: daqui mesmo · o Sr. Tobin traz amanhã cedo", Notebook.TextOf("cad-onde"));
            Notebook.ChooseStep();
            Assert.IsFalse(Notebook.Shown);
            Assert.AreEqual(7, _boot.State.Coins);
            Assert.IsNotNull(_boot.State.Glass.Ordered);
            Assert.IsNotNull(_boot.Reading.Active, "a legenda do pedido");
            yield return null;
            yield return null;

            _boot.OpenNotebook();
            var page = Notebook.Today;
            Assert.AreEqual(1, page.Arrivals.Count);
            StringAssert.Contains("0,2 m² de rubis", page.Arrivals[0].Content);
            StringAssert.StartsWith("Charrete do Sr. Tobin · ", page.Arrivals[0].Line);
            Assert.AreEqual("O vidro que faltava está pago. A charrete traz amanhã cedo.", page.GlassNote);
        }
    }
}
