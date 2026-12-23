using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// E12 · o painel do calendário de parede: Hoje, A caminho e a previsão de virar a folha (HTML: NV.calPainel,
    /// cal.act, cal.actLabel, cal.caption).
    /// </summary>
    public sealed class HouseCalendarPanelTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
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

        [UnityTest]
        public IEnumerator Panel_BeforeTheFirstDelivery_OnlyLooks_AndCloses()
        {
            yield return LoadScene();
            _boot.House.Find(RoomIds.Shop).Station("cal").Activate();
            yield return null;
            CollectionAssert.AreEqual(new[] { "Enter Olhar", "Esc Voltar" }, _boot.Controls.PillTexts.ToArray(),
                "HTML: cal.actLabel sem NV.virarLiberado");

            _boot.OpenCalendarPanel();
            yield return null;
            var conf = _boot.Confirm;
            Assert.IsTrue(conf.Shown);
            Assert.IsNull(conf.OkText, "sem a virada, só fechar");
            Assert.AreEqual("Fechar", conf.NoText);
            var lines = conf.Text.Split('\n');
            Assert.AreEqual("<color=#8A6A3A>HOJE</color> \u00B7 <b>quarta-feira, 3 de abril de 1907</b>", lines[0]);
            Assert.AreEqual("Dia livre", lines[1]);
            Assert.AreEqual("<color=#8A6A3A>A CAMINHO</color>", lines[3]);
            Assert.AreEqual("Nada a caminho.", lines[4]);
            Assert.AreEqual(5, lines.Length, "sem a previsão");

            yield return new WaitForSecondsRealtime(0.4f);
            conf.Cancel();
            yield return null;
            Assert.IsFalse(conf.Shown);
        }

        [UnityTest]
        public IEnumerator Panel_ListsWhatIsComing_PreviewsTheTurn_AndTurns()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Day = 3; // sexta
            s.Beat = 2;
            s.Mail.Clear();
            s.CurrentOrder = "E02";
            s.Orders["E02"] = OrderStage.Built;
            s.Measured = true;
            s.Built = true;
            s.Panels = PanelsLocation.Table;
            s.Glass ??= new GlassState();
            s.Glass.Ordered = new GlassAmounts().Set("az", 0.4);
            s.Pending.Add(new PendingPayment { OrderId = "E01" });

            StringAssert.EndsWith(" A caminho: vidro \u00B7 segunda cedo, charrete, vale de Lucy \u00B7 segunda",
                _boot.CalendarCaptionText(), "HTML: cal.caption, com o NV.fds da sexta");

            _boot.OpenCalendarPanel();
            yield return null;
            var conf = _boot.Confirm;
            var lines = conf.Text.Split('\n');
            StringAssert.StartsWith("Na mesa: ", lines[1]);
            StringAssert.EndsWith(" \u00B7 levar o painel ao p\u00E1tio", lines[1], "a etapa sem o parêntese");
            Assert.AreEqual("\u2022 <i>vidro</i> 0,4 m\u00B2 de azuis \u00B7 amanh\u00E3 cedo \u00B7 no seu p\u00E1tio", lines[4]);
            Assert.AreEqual("\u2022 <i>vale</i> de Lucy \u00B7 amanh\u00E3 cedo, com o correio", lines[5]);
            Assert.AreEqual("<color=#8A6A3A>VIRAR A FOLHA</color>", lines[7]);
            Assert.AreEqual("Segunda cedo chega: vidro \u00B7 segunda cedo, charrete, vale de Lucy \u00B7 segunda. O que est\u00E1 na mesa fica na mesa.",
                lines[8], "HTML: pv.msg sem a pergunta");
            Assert.AreEqual("Virar a folha", conf.OkText);
            Assert.AreEqual("Fechar", conf.NoText);

            yield return new WaitForSecondsRealtime(0.4f);
            conf.MoveFocus();
            conf.PressFocused();
            yield return null;
            Assert.IsTrue(_boot.DayCardScreen.Shown, "a folha virou");
            Assert.AreEqual(4, s.Day);
        }
    }
}
