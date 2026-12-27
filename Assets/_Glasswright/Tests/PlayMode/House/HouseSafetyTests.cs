using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.Characters;
using Glasswright.Core.Flow;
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
    /// A12, B17, C06 · as redes de segurança da casa: o vigia, quem ficou sem vidro e sem xelins, o ócio e o bilhete dos
    /// lençóis (HTML: NV.vigia, NV.vidCheckStuck, NV.ocioT, bilheteLencois).
    /// </summary>
    public sealed class HouseSafetyTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;

        private string Caption => _boot.Reading.Active?.Body.GetLocalizedString() ?? "";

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
            yield return null;
            _boot.Reading.Close(Time.realtimeSinceStartupAsDouble);
        }

        private IEnumerator WaitForCaption(string text, float seconds)
        {
            var until = Time.realtimeSinceStartup + seconds;
            while (!Caption.Contains(text) && Time.realtimeSinceStartup < until) yield return null;
            StringAssert.Contains(text, Caption);
        }

        // A E01 entregue, a E03 guardada no quadro, a estante vazia e a lata também.
        private void NoGlassAndNoCoins()
        {
            var s = _boot.State;
            GlassFlow.Init(s, _boot.Content);
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            s.Mail.Clear();
            s.Sheets.Clear();
            s.Ftue = 2;
            s.Beat = 1;
            s.Orders["E01"] = OrderStage.Delivered;
            s.Orders["E03"] = OrderStage.Letter;
            s.Glass.Guarded.Add("E03");
            s.Coins = 0;
            s.AdaPostcardSent = true;
        }

        [UnityTest]
        public IEnumerator NoGlassAndNoCoins_TheWatchOpensTheGallery_AndTobinBringsTheLetter()
        {
            yield return LoadScene();
            NoGlassAndNoCoins();
            Assert.IsEmpty(GuidanceRules.Exits(_boot.State, _boot.Content), "o jogador está preso");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("^Trava reparada"));
            yield return WaitForCaption("a Sra. Pembroke mandou isto de Bath", 8);
            Assert.AreEqual(CharacterId.Tobin, _boot.Characters.Current);
            Assert.IsTrue(_boot.State.GalleryUnlocked);
            Assert.AreEqual("pembroke", _boot.State.Mail.Single().LetterId);
            Assert.IsNotEmpty(GuidanceRules.Exits(_boot.State, _boot.Content));
        }

        [UnityTest]
        public IEnumerator Morning_WithoutGlassAndCoins_ShowsAdasNote()
        {
            yield return LoadScene();
            NoGlassAndNoCoins();
            _boot.State.GalleryUnlocked = true;
            _boot.State.KeptLetters.Add(new KeptLetter { LetterId = "pembroke", Day = 1 });
            _boot.ShowMorningCaption();
            StringAssert.Contains("Abra a pasta da galeria e refaça um desenho", Caption, "HTML: ada.semVidro");
            StringAssert.StartsWith("<i>Bilhete da Ada:</i>", Caption);
        }

        [UnityTest]
        public IEnumerator FreeMorning_SuggestsTheGallery_AfterTwoSeconds()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Mail.Clear();
            s.Sheets.Clear();
            s.Ftue = 2;
            s.Beat = 2;
            s.Day = 3;
            s.GalleryUnlocked = true;
            s.Orders["E01"] = s.Orders["E02"] = OrderStage.Delivered;
            Assert.IsTrue(IdleWatch.NothingPending(s, _boot.Content));
            yield return WaitForCaption("Dia livre: nenhuma encomenda hoje.", 5);
            Assert.IsTrue(s.IdleFirstShown);
        }
    }
}
