using System.Collections;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Tools;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.Sandbox
{
    /// <summary>
    /// E08 · o cartão de ferramenta nova na cena da mesa (prefab Screen_ToolCard; HTML: GWL8 SCR.cartao, cartProx): a
    /// fila da Ada pede o cartão da borda depois da referência; o cartão cobre a mesa e segura o teclado; o Enter só vale
    /// depois de ,6 s; ao fechar, a borda entra na barra com o bilhete e o cartão fica como visto.
    /// </summary>
    public sealed class BenchToolCardTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Sandbox_Bench.unity";

        private Keyboard _keyboard;
        private TablePiecesPreview _preview;
        private TablePieceInput _input;
        private BenchToolbarView _bar;
        private ToolCardView _card;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Load()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            yield return LocalizationSettings.InitializationOperation;
            _preview = Object.FindAnyObjectByType<TablePiecesPreview>();
            _preview.DirtyPieces = 0;
            _preview.ToolLevel = 0;
            _preview.OwnedTools = new string[0];
            _preview.Cut = CutKind.Classic;
            _preview.ToolTutorial = false;
            _preview.ToolIntroOn = true;
            yield return null;
            yield return null;
            _input = Object.FindAnyObjectByType<TablePieceInput>();
            _bar = Object.FindAnyObjectByType<BenchToolbarView>();
            _card = Object.FindAnyObjectByType<ToolCardView>();
            Assert.IsNotNull(_card, "cena sem o cartão de ferramenta");
            yield return new WaitForSeconds(.5f);
        }

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Card_AfterTheReference_ShowsTheBorderAndHoldsTheTable()
        {
            yield return Load();
            Assert.IsFalse(_card.Shown, "a referência abre sem cartão");
            _input.UseTool(BenchTool.Reference);
            // HTML: ftxA_prox 700 ms depois de usar.
            yield return new WaitForSeconds(.85f);

            Assert.IsTrue(_card.Shown, "o cartão da borda");
            Assert.AreEqual("FERRAMENTA NOVA", _card.TextOf("card-stamp"));
            Assert.AreEqual("DO ESTOJO DA ADA", _card.TextOf("card-from"));
            Assert.AreEqual("Borda", _card.TextOf("card-name"));
            Assert.AreEqual(
                "Deixa acesas só as peças da borda do vitral. As outras ficam apagadas até você desligar.",
                _card.TextOf("card-does"));
            Assert.AreEqual("B", _card.TextOf("card-key"));
            Assert.AreEqual("ou o botão Borda, à esquerda da mesa.", _card.TextOf("card-how"));
            Assert.AreEqual("“Comece pela borda. Quem cerca o desenho já sabe onde ele mora.” — A.",
                _card.TextOf("card-ada"));
            Assert.AreEqual("Entendi", _card.TextOf("card-ok-text"));
            Assert.IsTrue(_card.Demo.Playing);
            _card.Demo.Seek(.1);
            Assert.AreEqual("todas as peças", _card.Demo.Caption);
            _card.Demo.Seek(.7);
            Assert.AreEqual("só as peças da borda", _card.Demo.Caption);
            Assert.IsFalse(_input.enabled, "o papel cobre a mesa e segura o teclado");
            Assert.IsNull(_bar.Element("tools-border"), "a borda só entra no Entendi");
            Assert.IsNull(_bar.AdaNoteText);

            // O cartão abriu agora há pouco: o Enter de quem estava na mesa não o fecha.
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(_card.Shown);

            yield return new WaitForSeconds(.7f);
            Assert.IsTrue(_card.Ready);
            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(_card.Shown);
            Assert.IsFalse(_card.Demo.Playing);
            Assert.IsTrue(_input.enabled);
            CollectionAssert.Contains(_preview.IntroState.ToolCardsSeen, "borda");
            Assert.IsNotNull(_bar.Element("tools-border"));
            Assert.IsTrue(_bar.IsNew(BenchTool.Border));
            Assert.AreEqual("Comece pela borda. Quem cerca o desenho já sabe onde ele mora.", _bar.AdaNoteText);
        }

        [UnityTest]
        public IEnumerator Card_EnglishTextsWithTwoKeys()
        {
            yield return Load();
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("en");
            yield return LocalizationSettings.InitializationOperation;
            _preview.IntroState.ToolCardsSeen.Add("borda");
            _preview.IntroState.ToolIntros["referencia"] = new Glasswright.Core.State.ToolIntroRecord { Used = true };
            _preview.IntroState.ToolIntros["borda"] = new Glasswright.Core.State.ToolIntroRecord { Used = true };
            _preview.ToolLevel = 1;
            _preview.ToolIntroOn = true; // abre a mesa de novo com o nível 1
            yield return new WaitForSeconds(.6f);

            var intro = _preview.Intro;
            Assert.IsTrue(_card.Shown,
                $"o cartão do espalhar e juntar (fila: {(intro.Current == null ? "-" : string.Join("+", intro.Current))}, " +
                $"cartão pedido: {intro.PendingCard ?? "-"})");
            Assert.AreEqual("NEW TOOL", _card.TextOf("card-stamp"));
            Assert.AreEqual("Spread and Gather", _card.TextOf("card-name"));
            Assert.AreEqual("E", _card.TextOf("card-key"));
            Assert.AreEqual("J", _card.TextOf("card-key2"));
            Assert.AreEqual("Got it", _card.TextOf("card-ok-text"));
        }
    }
}
