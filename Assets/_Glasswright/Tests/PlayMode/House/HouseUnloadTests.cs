using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.Characters;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>C14 · a descarga do vidro pela charrete e o aviso da mesa sem vidro (HTML: NV.vidUnload, NV.descEscolha, NV.vidMesaMsg).</summary>
    public sealed class HouseUnloadTests : InputTestFixture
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

        private string Caption => _boot.Reading.Active?.Body.GetLocalizedString();

        // A E03 aceita e medida, com o vidro que falta na charrete.
        private IEnumerator Load()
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
            s.ActiveBoard = null;
            GlassFlow.Init(s, _boot.Content);
            s.GlassMode = GlassMode.On;
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            s.Orders["E01"] = OrderStage.Delivered;
            OrderFlow.Accept(s, _boot.Content, "E03");
            s.Measured = true;
            s.Glass.Cargo = GlassFlow.Shortfall(s, _boot.Content, "E03");
        }

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        // A fala no balão: um clique completa a digitação e o outro passa adiante.
        private void FinishSpeech()
        {
            var clock = Time.realtimeSinceStartupAsDouble;
            for (var i = 0; i < 2 && _boot.Reading.Active is { InBalloon: true }; i++) _boot.Reading.Advance(clock += 5);
        }

        private IEnumerator Unload()
        {
            _boot.Navigation.Enter(RoomIds.Yard);
            yield return null;
            var cart = _boot.House.Find(RoomIds.Yard).Station("carroca");
            Assert.AreEqual(CharacterId.Tobin, _boot.Characters.Current, "HTML: GWFIG.tobinPresente");
            cart.Activate();
            yield return null;
            StringAssert.StartsWith("“Bom dia! Trouxe o seu vidro.", Caption, "HTML: tobin.chega1, de perto");
            FinishSpeech();
            StringAssert.StartsWith("Na caçamba: ", Caption);
            cart.Activate();
            yield return null;
            Assert.IsTrue(_boot.Confirm.Shown, "HTML: NV.descEscolha");
            Assert.IsNull(_boot.State.Glass.Cargo);
            StringAssert.StartsWith("Na estante: ", Caption);
            StringAssert.EndsWith("O Sr. Tobin bate o chapéu e segue.", Caption);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        [UnityTest]
        public IEnumerator Table_WithoutTheGlass_SaysWhatIsMissing()
        {
            yield return Load();
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            var table = _boot.House.Find(RoomIds.Workshop).Station("mesa");
            table.Activate();
            yield return null;
            Assert.IsFalse(_boot.BenchOpen);
            StringAssert.StartsWith("Falta ", Caption);
            StringAssert.EndsWith("na estante. A charrete está no pátio.", Caption);
            Assert.AreEqual("Ver o que falta", table.Verb.GetLocalizedString());
        }

        [UnityTest]
        public IEnumerator Cart_Unloads_AndLeadsToTheTable()
        {
            yield return Load();
            yield return Unload();
            Assert.IsNull(_boot.State.Glass.AcceptedWithoutGlass, "HTML: NV.vidSemVResolve");
            yield return Tap(_keyboard.rightArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(RoomIds.Workshop, _boot.Navigation.Current);
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            Assert.AreEqual("E03", _boot.BenchOrder, "HTML: NV.descMesa");
        }

        [UnityTest]
        public IEnumerator Cart_Unloads_AndShowsTheRack()
        {
            yield return Load();
            yield return Unload();
            yield return Tap(_keyboard.enterKey);
            yield return null;
            Assert.AreEqual(RoomIds.Workshop, _boot.Navigation.Current);
            Assert.AreSame(_boot.House.Find(RoomIds.Workshop).Station("vidros"), _boot.House.Zoomed, "HTML: NV.GWdescEstante");
            Assert.IsNull(_boot.Owner.Top);
        }

        [UnityTest]
        public IEnumerator Escape_StaysInTheYard_WithTheGlassAlreadyStored()
        {
            yield return Load();
            _boot.State.Measured = false;
            yield return Unload();
            Assert.AreEqual("Fechar", _boot.Confirm.NoText, "sem vitral medido não há mesa a oferecer");
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_boot.Confirm.Shown);
            Assert.AreEqual(RoomIds.Yard, _boot.Navigation.Current);
            _boot.UnloadTheCart();
            Assert.IsFalse(_boot.Confirm.Shown, "a charrete já está vazia");
        }
    }
}
