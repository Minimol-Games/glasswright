using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.State;
using Glasswright.Framework.Input;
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
    /// E13, B14 · a Gazeta de Merrowby: sai na manhã seguinte ao título novo, toma a tela, e o recorte vai para o caderno (HTML:
    /// NV.tituloMomento, GW94.gazeta e GW94.recortesHtml).
    /// </summary>
    public sealed class HouseGazetteTests : InputTestFixture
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

        private string Caption => _boot.Reading.Active?.Body.GetLocalizedString();

        private IEnumerator Load(int title, string order)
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
            s.CurrentOrder = null;
            s.Day = 2;
            foreach (var e in new[] { "E01", "E02", "E03" }) s.Orders[e] = OrderStage.Delivered;
            s.Prestige = _boot.Content.TitleThresholds[title];
            s.PendingTitleIndex = title;
            s.PendingTitleOrder = order;
        }

        private IEnumerator Until(System.Func<bool> done)
        {
            for (var i = 0; i < 600 && !done(); i++) yield return null;
            Assert.IsTrue(done());
        }

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        [UnityTest]
        public IEnumerator NewTitle_ComesOutInTheMorning_AndTheCuttingGoesToTheNotebook()
        {
            yield return Load(1, "E02");
            var s = _boot.State;
            var paper = _boot.GazetteScreen;
            _boot.TurnDay();
            yield return null;
            Assert.IsFalse(paper.Shown);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Until(() =>
            {
                if (_boot.DayCardScreen.Shown) _boot.DayCardScreen.Press();
                // O Sr. Pell bate antes: o jornal espera a fala dele (HTML: GWbatida).
                if (_boot.Reading.Active is { InBalloon: true }) _boot.Reading.Advance(Time.realtimeSinceStartupAsDouble);
                return paper.Shown;
            });
            Assert.AreEqual(InputLayer.Takeover, _boot.Owner.Top);
            Assert.IsFalse(_boot.Captions.Visible, "o véu deixa ver a loja, sem o HUD");
            Assert.AreEqual("GAZETA DE MERROWBY", paper.TextOf("gaz-nome"));
            Assert.AreEqual("A Oficina Penrose tem nova oficial de vitrais", paper.TextOf("gaz-manchete"));
            StringAssert.Contains("Com “Pássaros na sala”, instalado ontem na casa dos Ellery, a cidade", paper.TextOf("gaz-abre"));
            Assert.AreEqual("“Pássaros na sala”, feito para a família Ellery. Gravura do nosso desenhista.", paper.TextOf("gaz-legenda"));
            Assert.AreEqual("Oficial de vitrais", paper.TextOf("gaz-titulo"));

            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(paper.Shown, "o botão espera a folha ser vista");
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(paper.Shown, "só o botão fecha");
            Assert.AreEqual(InputLayer.Takeover, _boot.Owner.Top, "nem a pausa abre");
            yield return Tap(_keyboard.enterKey);
            yield return null;
            Assert.IsFalse(paper.Shown);
            Assert.IsNull(_boot.Owner.Top);
            Assert.IsTrue(_boot.Captions.Visible);
            Assert.IsNull(s.PendingTitleIndex);
            StringAssert.StartsWith("O recorte foi para o", Caption);
            _boot.Reading.Close(Time.realtimeSinceStartupAsDouble);

            var craft = _boot.CraftContent(8, 4);
            Assert.AreEqual("Recortes da Gazeta", craft.CuttingsHeading);
            Assert.AreEqual("A Oficina Penrose tem nova oficial de vitrais", craft.Cuttings[0].Key);
        }

        [UnityTest]
        public IEnumerator LetterOrder_WasSent_AndThePaperWaitsForTheHouse()
        {
            yield return Load(5, "E03");
            var paper = _boot.GazetteScreen;
            var called = 0;
            using (_boot.Owner.Open(InputLayer.Confirm))
            {
                _boot.ShowGazette(() => called++);
                yield return null;
                yield return null;
                Assert.IsFalse(paper.Shown);
            }
            yield return Until(() => paper.Shown);
            StringAssert.Contains("“A coruja de Brackenford”, despachado ontem para Brackenford, a cidade passou a dizer <b>mestre vitralista</b>",
                paper.TextOf("gaz-abre"));
            Assert.AreEqual(0, called);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Tap(_gamepad.buttonSouth);
            yield return null;
            Assert.IsFalse(paper.Shown);

            _boot.Reading.Close(Time.realtimeSinceStartupAsDouble);
            called = 0;
            _boot.ShowGazette(() => called++);
            Assert.AreEqual(1, called, "sem título novo, a manhã segue");
            Assert.IsFalse(paper.Shown);
        }
    }
}
