using System.Collections;
using Glasswright.App.House;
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
    /// C01 · a folha do calendário, o quadro de encomendas, o desenho da encomenda e a foto de 1889. HTML: ge.calT, ew, O0 e
    /// GW94fotoDraw.
    /// </summary>
    public sealed class HouseShopPapersTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Load(string locale)
        {
            yield return LocalizationSettings.InitializationOperation;
            yield return Speak(locale);
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            yield return null;
            _boot.Navigation.Enter(RoomIds.Shop);
            yield return Frames();
        }

        private static IEnumerator Speak(string locale)
        {
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(locale);
            yield return null;
        }

        private static IEnumerator Frames()
        {
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator BackToPortuguese() => Speak("pt-BR");

        [UnityTest]
        public IEnumerator Calendar_ShowsTheDayAndFollowsIt()
        {
            yield return Load("pt-BR");
            var paper = _boot.CalendarPaper;
            Assert.AreEqual("ABRIL · 1907|3|quarta-feira", paper.Shown);
            Assert.IsFalse(paper.Lifted);
            AssertOnSheet(paper, paper.Texture);

            _boot.State.Day = 10;
            _boot.State.Beat = 2;
            _boot.State.Mail.Clear();
            yield return Frames();
            Assert.AreEqual("ABRIL · 1907|16|terça-feira", paper.Shown);
            Assert.AreEqual(IdleWatch.NothingPending(_boot.State, _boot.Content), paper.Lifted);
            Assert.IsTrue(paper.Lifted, "HTML: o canto da folha levanta enquanto nada está pendente");

            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return Frames();
            _boot.Navigation.Enter(RoomIds.Shop);
            yield return Frames();
            Assert.AreEqual("ABRIL · 1907|16|terça-feira", paper.Shown, "a volta ao cômodo refaz o painel");
        }

        [UnityTest]
        public IEnumerator Board_FollowsTheOrder()
        {
            yield return Load("pt-BR");
            var board = _boot.OrderBoardPaper;
            AssertOnSheet(board, board.Texture);
            Assert.AreEqual("ENCOMENDAS", board.Title);
            Assert.AreEqual("", board.MainText(), "quadro vazio no jogo novo");

            var s = _boot.State;
            s.CurrentOrder = "E01";
            s.Accepted = true;
            yield return Frames();
            Assert.AreEqual("Lucy Bunting|>Medida|-Na mesa|-Embalada|-Instalada|Padaria da Lucy", board.MainText());

            s.Measured = true;
            s.Built = true;
            s.Panels = PanelsLocation.Table;
            yield return Frames();
            Assert.AreEqual("Lucy Bunting|+Medida|+Na mesa|>Embalada|-Instalada|Padaria da Lucy", board.MainText());

            s.Orders["E01"] = OrderStage.Delivered;
            s.CurrentOrder = null;
            yield return Frames();
            Assert.AreEqual("", board.MainText());
            StringAssert.StartsWith("Lucy Bunting|", board.PastText(0));
            StringAssert.EndsWith("|ENTREGUE", board.PastText(0));
            Assert.AreEqual("", board.PastText(1));
        }

        [UnityTest]
        public IEnumerator Board_GuardedLetter_WaitsForTheGlass()
        {
            yield return Load("en");
            var s = _boot.State;
            GlassFlow.Init(s, _boot.Content);
            s.GlassMode = GlassMode.On;
            var need = _boot.Content.GlassNeed("E03");
            foreach (var f in need.Families) s.Glass.Stock.Set(f, 0);
            s.Glass.Guarded.Add("E03");
            yield return Frames();
            var board = _boot.OrderBoardPaper;
            StringAssert.Contains("|waiting for ", board.MainText());
            StringAssert.EndsWith("|by letter", board.MainText());

            foreach (var f in need.Families) s.Glass.Stock.Set(f, need.Get(f));
            yield return Frames();
            StringAssert.Contains("|GLASS READY|", board.MainText());

            yield return Speak("es");
            yield return Frames();
            StringAssert.Contains("|VIDRIO LISTO|", board.MainText(), "o quadro segue a língua");
        }

        [UnityTest]
        public IEnumerator Drawing_FollowsTheMeasure()
        {
            yield return Load("pt-BR");
            var drawing = _boot.OrderDrawing;
            AssertOnSheet(drawing, drawing.Texture);
            Assert.AreEqual("Nenhum desenho por enquanto", drawing.Shown);

            var s = _boot.State;
            s.CurrentOrder = "E01";
            s.CurrentKind = OrderKind.City;
            s.Accepted = true;
            yield return Frames();
            StringAssert.Contains("|?|?|", drawing.Shown);
            StringAssert.EndsWith("|escala 1:10 · ? × ? · falta medir", drawing.Shown);

            s.Measured = true;
            s.MeasuredDay = 2;
            s.MeasureGrades["w"] = MeasureGrade.Exact;
            yield return Frames();
            StringAssert.Contains(" cm ±0,5%|", drawing.Shown.Replace("· ", ""));
            StringAssert.EndsWith(" cm · medido em 4 de abril", drawing.Shown);

            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return Frames();
            _boot.Navigation.Enter(RoomIds.Shop);
            yield return Frames();
            StringAssert.EndsWith(" cm · medido em 4 de abril", drawing.Shown, "a volta ao cômodo refaz o painel");

            s.CurrentOrder = "E03";
            s.CurrentKind = OrderKind.Letter;
            yield return Speak("en");
            yield return Frames();
            StringAssert.Contains(" · measurement sent by ", drawing.Shown);
            StringAssert.DoesNotContain("±", drawing.Shown, "HTML: carta não tem precisão");
        }

        [UnityTest]
        public IEnumerator Photo_ShowsThePictureAndAdasHandwriting()
        {
            yield return Load("pt-BR");
            var station = _boot.House.Find(RoomIds.Shop).Station("foto");
            var front = station.transform.Find("Model/Front");
            Assert.AreEqual("photo-1889", front.GetComponent<Renderer>().sharedMaterial.GetTexture("_BaseMap").name);
            var back = _boot.PhotoBackPaper;
            AssertOnSheet(back, back.Texture);
            Assert.AreEqual("A melhor aprendiz que tive.|A oficina sempre foi um pouco sua.|Merrowby-on-Sea · verão de 1889", back.Shown);
            yield return Speak("en");
            yield return Frames();
            StringAssert.EndsWith("|Merrowby-on-Sea · summer of 1889", back.Shown);
        }

        private static void AssertOnSheet(Component view, Texture texture)
        {
            Assert.IsNotNull(texture);
            foreach (var r in view.GetComponentsInChildren<Renderer>(true))
            {
                var block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                if (block.GetTexture("_BaseMap") == texture) return;
            }
            Assert.Fail("nenhuma face mostra o papel");
        }
    }
}
