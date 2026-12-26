using System.Collections;
using System.Linq;
using Glasswright.App.House;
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

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// E03 · o registro da estante: abre de perto na estante de vidros, conta o que há, o que vem e o que falta, e leva à
    /// Glass Co. ou à pasta da galeria (HTML: SCR.est).
    /// </summary>
    public sealed class HouseRackLedgerTests : InputTestFixture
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

        private RackLedgerView Screen => _boot.RackScreen;

        private RackPage Page => Screen.Page;

        private RackRow Row(string family) => Page.Rows.First(r => r.Family == family);

        private IEnumerator Load(int coins)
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
            s.Coins = coins;
            foreach (var e in new[] { "E01", "E02", "E03" }) s.Orders[e] = OrderStage.Delivered;
            s.Orders["E05"] = OrderStage.Accepted;
            s.CurrentOrder = "E05";
            s.GalleryUnlocked = true;
            s.Glass ??= new GlassState();
            foreach (var f in GlassSheets.RackFamilies) s.Glass.Stock.Set(f, 0);
            s.Glass.AcceptedWithoutGlass = "E05";
        }

        // De perto, a ação da estação abre o registro.
        private IEnumerator OpenIt()
        {
            _boot.Navigation.Enter(RoomIds.Workshop);
            var rack = _boot.House.Find(RoomIds.Workshop).Station("vidros");
            rack.Activate();
            yield return null;
            rack.Activate();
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
        public IEnumerator EmptyRack_ShowsWhatIsMissing_AndTheFolderPaysForIt()
        {
            yield return Load(5);
            yield return OpenIt();
            Assert.AreEqual("Registro da estante", Screen.TextOf("est-folha-titulo"));
            CollectionAssert.AreEqual(
                new[] { "Rubis|0,2 m²|faltam 0,2", "Âmbares|0,3 m²|faltam 0,3", "Verdes|—|", "Azuis|0,2 m²|faltam 0,2", "Claros|—|" },
                Page.Rows.Select(r => $"{r.Name}|{r.Need}|{r.NeedNote}"));
            Assert.AreEqual("vazio", Row("rb").Empty);
            Assert.AreEqual("Irene: faltam 0,7 m² (uns 53 xelins).", Screen.TextOf("est-veredito"));
            Assert.AreEqual("RUBIS · 100 XELINS O M² · NO CATÁLOGO DO SR. HALE", Screen.TextOf("est-catalogo-cab"));
            CollectionAssert.AreEqual(new[] { "Rubi catedral", "Rosa antigo", "Rubi martelado" }, Page.Catalogue.Select(c => c.Value));
            Assert.AreEqual("Faltou dinheiro para o vidro?", Screen.TextOf("est-bilhete-titulo"));

            yield return Tap(_keyboard.downArrowKey);
            Assert.IsTrue(Row("am").Selected);
            StringAssert.StartsWith("ÂMBARES · 70 XELINS", Screen.TextOf("est-catalogo-cab"));

            yield return Tap(_keyboard.mKey);
            Assert.IsFalse(Screen.Shown);
            Assert.AreEqual(RoomIds.Workshop, _boot.Navigation.Current);
            StringAssert.StartsWith("A galeria de Bath", _boot.Reading.Active?.Body.GetLocalizedString());
        }

        [UnityTest]
        public IEnumerator OrderedAndInTheYard_SayWhereTheGlassIs()
        {
            yield return Load(90);
            yield return OpenIt();
            Assert.IsNull(Screen.TextOf("est-bilhete-titulo"), "a lata paga o que falta");
            yield return Tap(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(Screen.Shown);
            Assert.AreEqual(RoomIds.Workshop, _boot.Navigation.Current, "o Esc não atravessa para a casa");

            var glass = _boot.State.Glass;
            glass.Ordered = new GlassAmounts().Set("rb", 0.2).Set("am", 0.4);
            glass.Stock.Set("az", 0.2);
            glass.Stock.Set("vd", 4.3);
            _boot.OpenRackLedger();
            yield return null;
            Assert.AreEqual("+ 0,4 m²|charrete, amanhã cedo|A caminho|+0,4 m² · amanhã cedo",
                $"{Row("am").Coming}|{Row("am").ComingWhere}|{Row("am").TagTitle}|{Row("am").TagText}");
            Assert.AreEqual("✓ com a charrete", Row("am").NeedNote);
            Assert.AreEqual("✓ há na estante", Row("az").NeedNote);
            Assert.AreEqual("+3", Row("vd").MoreMarks);
            Assert.AreEqual("Descarregado. O lápis virou tinta.", Screen.TextOf("est-chegou"));
            yield return Tap(_keyboard.escapeKey);
            yield return null;

            glass.Cargo = glass.Ordered;
            glass.Ordered = null;
            glass.Stock.Set("vd", 4.0);
            _boot.State.Day = 3;
            _boot.OpenRackLedger();
            yield return null;
            Assert.AreEqual("no pátio, falta descarregar", Row("rb").ComingWhere);
            Assert.AreEqual("usei 0,3 dos verdes", Row("vd").Used);
            Assert.IsNull(Screen.TextOf("est-chegou"));
            Assert.AreEqual("Vidro pago chega na charrete, segunda cedo.", Screen.TextOf("est-rodape"), "dia 3 é sexta");
            yield return Tap(_keyboard.escapeKey);
        }

        [UnityTest]
        public IEnumerator Gamepad_GoesToTheGlassCoOnTheMap()
        {
            yield return Load(90);
            yield return OpenIt();
            yield return Tap(_gamepad.dpad.down);
            Assert.AreEqual("↑↓ família X ir à Glass Co. B voltar", Screen.HintText);
            yield return Tap(_gamepad.buttonWest);
            yield return null;
            Assert.IsFalse(Screen.Shown);
            Assert.AreEqual(ScreenIds.Map, _boot.Navigation.Screen);
        }

        [UnityTest]
        public IEnumerator ClosedGlassCo_SaysWhyAndHidesTheButton()
        {
            yield return Load(5);
            _boot.State.Mail.Add(new MailItem { Kind = MailKind.Letter, LetterId = "hale" });
            _boot.State.GlassCoAccount = false;
            foreach (var e in new[] { "E01", "E02", "E03" }) _boot.State.Orders[e] = OrderStage.NotArrived;
            _boot.OpenRackLedger();
            yield return null;
            Assert.IsNull(Screen.TextOf("est-loja-texto"));
            StringAssert.StartsWith("O Sr. Hale escreveu à oficina", Screen.TextOf("est-rodape"));
            yield return Tap(_keyboard.gKey);
            Assert.IsTrue(Screen.Shown, "a tecla G não faz nada");
            yield return Tap(_keyboard.escapeKey);
        }
    }
}
