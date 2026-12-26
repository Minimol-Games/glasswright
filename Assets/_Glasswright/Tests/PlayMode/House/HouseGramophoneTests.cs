using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Framework.Picking;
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
    /// C17 · o gramofone de perto: a estação da loja o abre; trocar de disco, mover a agulha e dar corda
    /// (HTML: ln("vitrola")).
    /// </summary>
    public sealed class HouseGramophoneTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";
        private const int Padaria = 1;
        private const int Sala = 2;

        private HouseBootstrap _boot;
        private Keyboard _keyboard;
        private Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Open(params string[] owned)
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
            foreach (var id in owned) _boot.State.OwnedRecords.Add(id);
            Enter();
            yield return null;
        }

        private void Enter()
        {
            _boot.House.Find(RoomIds.Shop).Station("vit").Activate();
            Assert.AreEqual(ScreenIds.Gramophone, _boot.Navigation.Screen);
        }

        private string Caption => _boot.Reading.Active?.Body.GetLocalizedString();

        private void CloseLine()
        {
            var clock = Time.realtimeSinceStartupAsDouble;
            for (var i = 0; i < 3 && _boot.Reading.Active != null; i++) _boot.Reading.Advance(clock += 5);
        }

        private static string Verb(Hotspot h) => h.Verb.GetLocalizedString();

        private static string Hint => Object.FindAnyObjectByType<CaptionView>().CurrentScreenHint;

        [UnityTest]
        public IEnumerator Open_FirstDay_PlaysTheHouseRecord()
        {
            yield return Open();
            Assert.AreEqual("Tocando: <b>Manhã na Oficina</b>.", Caption, "f4460114");
            Assert.IsTrue(_boot.Gramophone.NeedleDown);
            Assert.IsFalse(_boot.Gramophone.Sleeve(0).gameObject.activeSelf, "a capa da casa está no cavalete");
            Assert.AreEqual("TOCANDO AGORA", _boot.GramophonePapers.PlateText);
            Assert.That(Hint, Is.Null.Or.Empty, "com um disco só não há troca");
        }

        [UnityTest]
        public IEnumerator Cabinet_ShowsOwnedComingVacantAndNotInDemo()
        {
            yield return Open("padaria");
            _boot.State.OrderedRecords.Add(new RecordOrder { RecordId = "sala", ArrivalDay = 3 });
            _boot.GoBack();
            Enter();
            var papers = _boot.GramophonePapers;
            Assert.AreEqual("da casa|Manhã na\nOficina", papers.TextOf(0));
            Assert.AreEqual("N.º 1|Valsa\ndas Sete", papers.TextOf(1));
            Assert.AreEqual("a caminho|Os Pássaros\nda Manhã|5 de abril", papers.TextOf(2));
            Assert.AreEqual("N.º 3|vago", papers.TextOf(3));
            Assert.AreEqual("N.º 12", papers.TextOf(12));
            Assert.AreEqual("Tocar “Valsa das Sete”", Verb(_boot.Gramophone.Sleeve(1)));
            Assert.AreEqual("A caminho · chega 5 de abril", Verb(_boot.Gramophone.Sleeve(2)));
            Assert.AreEqual("Pedir pelo catálogo", Verb(_boot.Gramophone.Sleeve(3)));
            Assert.AreEqual("Fora da demo", Verb(_boot.Gramophone.Sleeve(12)));

            _boot.Gramophone.Sleeve(12).Activate();
            Assert.AreEqual("Este disco vem no jogo completo.", Caption, "68c86c64");
            CloseLine();
            _boot.Gramophone.Sleeve(3).Activate();
            Assert.IsTrue(_boot.CatalogueScreen.Shown, "67aefd1f: a divisória vaga abre o catálogo");
            Assert.AreEqual("biblioteca", _boot.Catalogue.Selected);
            Assert.AreEqual("oficina", _boot.State.RecordOnPlatter);
        }

        [UnityTest]
        public IEnumerator Sleeve_OfAnOwnedRecord_ChangesTheRecord()
        {
            yield return Open("padaria", "sala");
            Assert.AreEqual("Para trocar de disco, escolha outro envelope", Hint, "00312bac");
            CloseLine();
            _boot.Gramophone.Sleeve(Padaria).Activate();
            Assert.AreEqual("padaria", _boot.State.RecordOnPlatter);
            Assert.AreEqual("Tocando: <b>Valsa das Sete</b>.", Caption);
            Assert.IsTrue(_boot.Gramophone.Sleeve(0).gameObject.activeSelf, "a capa da casa volta ao lugar");
            CloseLine();
            _boot.Gramophone.EaselSpot.Activate();
            Assert.AreEqual("<b>Valsa das Sete</b> · piano e violino\n<i>Anjo Escrevente · n.º 2207 · rótulo âmbar</i>", Caption);
        }

        [UnityTest]
        public IEnumerator Needle_Lifted_StopsTheRecordAndLocksTheSleeves()
        {
            yield return Open("padaria");
            Assert.AreEqual("Levantar a agulha", Verb(_boot.Gramophone.ArmSpot), "51ec8d96");
            _boot.Gramophone.ArmSpot.Activate();
            Assert.IsFalse(_boot.State.RecordPlaying);
            Assert.IsNull(_boot.Reading.Active, "a legenda sai com a música");
            Assert.AreEqual("NO PRATO", _boot.GramophonePapers.PlateText);
            Assert.AreEqual("Baixe a agulha sobre o disco", Hint, "db0e7465");
            _boot.Gramophone.Sleeve(Padaria).Activate();
            Assert.AreEqual("oficina", _boot.State.RecordOnPlatter, "só troca com a agulha no disco");

            _boot.GoBack();
            Enter();
            Assert.AreEqual("1 de 12 discos do catálogo no gabinete. O catálogo do Anjo Escrevente está em cima do gabinete, à direita.", Caption, "9548d021");
            CloseLine();
            _boot.Gramophone.ArmSpot.Activate();
            Assert.IsTrue(_boot.State.RecordPlaying);
            Assert.IsTrue(_boot.Gramophone.NeedleDown);
            Assert.AreEqual("Tocando: <b>Manhã na Oficina</b>.", Caption);
        }

        [UnityTest]
        public IEnumerator Open_NeedleUpWithTheWholeDemo_SaysTheCabinetIsFull()
        {
            yield return Open("padaria", "sala", "biblioteca");
            _boot.Gramophone.ArmSpot.Activate();
            _boot.GoBack();
            Enter();
            StringAssert.StartsWith("Os três discos desta demo já estão no gabinete.", Caption, "89f45de8");
        }

        private void TireTheSpring()
        {
            for (var t = 0; t < 122; t++) _boot.Spring.Advance(5);
        }

        [UnityTest]
        public IEnumerator Spring_Tired_IsWoundByHoldingTheKey()
        {
            yield return Open();
            CloseLine();
            TireTheSpring();
            yield return null;
            _boot.Input.Focus(_boot.Gramophone.CrankSpot);
            Assert.AreEqual("Dar corda de novo", Verb(_boot.Gramophone.CrankSpot), "f3665c88");
            Press(_keyboard.enterKey);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsTrue(_boot.Spring.IsTired(false), "ainda não deu as três voltas");
            yield return new WaitForSecondsRealtime(1.1f);
            Release(_keyboard.enterKey);
            Assert.IsFalse(_boot.Spring.IsTired(false));
            Assert.AreEqual(_boot.Gramophone.ArmSpot, _boot.Input.Focused, "corda dada, a manivela descansa");
        }

        [UnityTest]
        public IEnumerator Spring_Tired_IsWoundWithTheMouse()
        {
            yield return Open();
            CloseLine();
            TireTheSpring();
            yield return null;
            var camera = Camera.main;
            Set(_mouse.position, (Vector2)camera.WorldToScreenPoint(_boot.Gramophone.CrankSpot.transform.position));
            yield return null;
            Press(_mouse.leftButton);
            yield return new WaitForSecondsRealtime(1.5f);
            Release(_mouse.leftButton);
            yield return null;
            Assert.IsFalse(_boot.Spring.IsTired(false));
        }

        [UnityTest]
        public IEnumerator Open_WithATiredSpring_SaysSo()
        {
            yield return Open();
            _boot.GoBack();
            TireTheSpring();
            Enter();
            Assert.AreEqual("Tocando: <b>Manhã na Oficina</b>. <i>A corda está no fim.</i>", Caption, "a55e8880");
        }
    }
}
