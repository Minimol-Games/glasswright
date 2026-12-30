using Glasswright.UI.Hud;
using Glasswright.UI.Paper;
using NUnit.Framework;
using UnityEngine;

namespace Glasswright.PlayMode.Tests
{
    /// <summary>E07, E10 · o papel e a mesa do caderno e a moeda do saldo, com os números do CSS do HTML.</summary>
    public sealed class PaperSheetTests
    {
        private static readonly Vector2 Page = new Vector2(641, 736);

        [Test]
        public void LightAt_TheCentreOfTheCircle_IsHalf() =>
            Assert.AreEqual(0.5f, PaperSheet.LightAt(new Vector2(Page.x * .2f, Page.y * .1f), Page), 1e-4f);

        [Test]
        public void LightAt_60PercentOfTheFarthestCorner_IsNone()
        {
            var centre = new Vector2(Page.x * .2f, Page.y * .1f);
            var reach = (Page - centre).magnitude * .6f;
            Assert.AreEqual(0.25f, PaperSheet.LightAt(centre + new Vector2(0, reach / 2), Page), 1e-3f);
            Assert.AreEqual(0f, PaperSheet.LightAt(centre + new Vector2(0, reach), Page), 1e-4f);
            Assert.AreEqual(0f, PaperSheet.LightAt(Page, Page), 1e-4f);
        }

        // HTML: inset 22px 0 26px -18px: a borda da sombra fica a 22 − 18 = 4 px da lombada, com metade da opacidade.
        [Test]
        public void SpineAt_4PixelsFromTheSpine_IsHalfTheShadow()
        {
            Assert.AreEqual(0.25f, PaperSheet.SpineAt(4), 1e-3f);
            Assert.Greater(PaperSheet.SpineAt(0), 0.25f);
            Assert.Less(PaperSheet.SpineAt(45), 0.01f);
        }

        [Test]
        public void LinearAlpha_OfBlack_MatchesTheBrowserBlend()
        {
            var alpha = SoftShadow.LinearAlpha(0.9f, 0f, 0.5f);
            var mixed = Mathf.LinearToGammaSpace(Mathf.GammaToLinearSpace(0.9f) * (1 - alpha));
            Assert.AreEqual(0.45f, mixed, 0.005f);
        }

        [Test]
        public void DeskAt_TheStopsOfTheGradient_AreTheColoursOfTheHtml()
        {
            var size = new Vector2(1600, 900);
            var centre = new Vector2(640, 405);
            AssertColour(new Color32(74, 50, 31, 255), PaperDesk.At(centre, size));
            AssertColour(new Color32(43, 28, 17, 255), PaperDesk.At(centre + new Vector2(660, 0), size));
            AssertColour(new Color32(23, 15, 9, 255), PaperDesk.At(new Vector2(1600, 900), size));
        }

        [Test]
        public void Place_OfTheTabPulledOut_FollowsTheTranslate() =>
            Assert.AreEqual(new Rect(92, 20, 140, 74), PaperShadow.Place(new Rect(100, 20, 140, 74), new Vector3(-8, 0)));

        [Test]
        public void Coin_HasTheThickRingOfTheHtml() => Assert.AreEqual(4.7f / 16.3f, CoinArt.RingShare, 0.002f);

        [Test]
        public void InsetShadeAt_IsHalfOnTheEdge_AndFadesInside()
        {
            var box = new Vector2(960, 768);
            Assert.AreEqual(0.5f, InsetShade.At(new Vector2(0, 384), box, 60), 1e-3f);
            Assert.AreEqual(0.75f, InsetShade.At(Vector2.zero, box, 60), 1e-3f, "no canto as duas beiradas se somam");
            Assert.Less(InsetShade.At(box / 2, box, 60), 0.001f);
        }

        [Test]
        public void IsOpaque_TranslucentPaper_CastsNoShadow()
        {
            Assert.IsTrue(PaperShadow.IsOpaque(new Color32(47, 74, 58, 255)));
            Assert.IsFalse(PaperShadow.IsOpaque(new Color(0.9f, 0.86f, 0.74f, 0.55f)), "a prancha nova");
            Assert.IsFalse(PaperShadow.IsOpaque(Color.clear), "a ferramenta que vem pelo correio");
        }

        // HTML: a cor lida no navegador em três pontos da pasta, com o grão do papel, que o porte não tem.
        [TestCase(1000, 480, 231, 213, 174)]
        [TestCase(50, 480, 221, 201, 155)]
        [TestCase(760, 860, 223, 203, 158)]
        public void FolderPaperAt_MatchesTheBrowser(float x, float y, float r, float g, float b)
        {
            var c = FolderPaper.At(new Vector2(x, y), new Vector2(1600, 900));
            Assert.AreEqual(r, c.r * 255, 4f);
            Assert.AreEqual(g, c.g * 255, 4f);
            Assert.AreEqual(b, c.b * 255, 4f);
        }

        [Test]
        public void NewsPaperLightAt_FadesFromTheTopLeft()
        {
            var sheet = new Vector2(900, 700);
            Assert.AreEqual(0.35f, NewsPaper.LightAt(new Vector2(180, 70), sheet), 1e-4f);
            Assert.AreEqual(0f, NewsPaper.LightAt(sheet, sheet), 1e-4f);
        }

        [TestCase(480, 0, TestName = "SpeechDrop_ShortList_StaysPut")]
        [TestCase(530, 38, TestName = "SpeechDrop_LongList_GoesDown")]
        [TestCase(700, 86, TestName = "SpeechDrop_StopsAboveTheCounter")]
        public void SpeechDrop(float listEnd, float drop) =>
            Assert.AreEqual(drop, GlassCoView.SpeechDrop(listEnd, new Rect(1294, 500, 270, 100), 700), 0.01f);

        [Test]
        public void NewsPaperVeilAt_LetsTheShopShowInTheMiddle()
        {
            var screen = new Vector2(1600, 900);
            Assert.AreEqual(0.82f, NewsPaper.VeilAt(new Vector2(800, 378), screen).a, 1e-3f);
            Assert.AreEqual(0.95f, NewsPaper.VeilAt(screen, screen).a, 1e-3f);
        }

        [Test]
        public void BackButtonFoot_OfThePaperOfTheHtml_IsTheLowerColour() =>
            AssertColour(new Color32(234, 220, 184, 255), BackButtonArt.Foot(new Color32(249, 241, 221, 255)));

        private static void AssertColour(Color expected, Color actual)
        {
            Assert.AreEqual(expected.r, actual.r, 0.003f);
            Assert.AreEqual(expected.g, actual.g, 0.003f);
            Assert.AreEqual(expected.b, actual.b, 0.003f);
        }
    }
}
