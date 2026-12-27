using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>A12 · sem vidro e sem xelins, a galeria se libera (HTML: NV.vidCheckStuck, NV.galLiberar).</summary>
    public sealed class GlassSafetyTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState Stuck()
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            GlassFlow.Init(s, C);
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 0);
            s.Orders["E03"] = OrderStage.Letter;
            s.Glass.Guarded.Add("E03");
            s.Coins = 0;
            return s;
        }

        [Test]
        public void IsStuck_NoGlassAndNoCoins_IsTrue() => Assert.IsTrue(GlassSafety.IsStuck(Stuck(), C));

        [Test]
        public void IsStuck_WithTheCoins_IsFalse()
        {
            var s = Stuck();
            s.Coins = GlassRules.Cost(GlassFlow.Shortfall(s, C, "E03"), C.FamilyPrices);
            Assert.IsFalse(GlassSafety.IsStuck(s, C));
            s.Coins--;
            Assert.IsTrue(GlassSafety.IsStuck(s, C));
        }

        [Test]
        public void IsStuck_WithGlassOnTheWay_IsFalse()
        {
            var s = Stuck();
            s.Glass.Ordered = GlassFlow.Shortfall(s, C, "E03");
            Assert.IsFalse(GlassSafety.IsStuck(s, C));
        }

        [Test]
        public void UnlockGallery_BringsTheLetter_Once()
        {
            var s = Stuck();
            Assert.IsTrue(GlassSafety.UnlockGallery(s));
            Assert.IsTrue(s.GalleryUnlocked);
            Assert.IsFalse(GlassSafety.UnlockGallery(s));
            DayFlow.EnterBeat(s, C, 2);
            Assert.AreEqual(1, s.Mail.Count(m => m.LetterId == "pembroke"), "a batida 2 não repete a carta");
            Assert.AreEqual(1, s.Mail.Count(m => m.LetterId == "lucy"));
        }

        [Test]
        public void SheetsNote_OnDayTwo_ComesOnce()
        {
            var s = NewGameFactory.Create(C);
            Assert.IsFalse(DustSheets.TakeNote(s), "dia 1");
            s.Day = 2;
            Assert.IsTrue(DustSheets.TakeNote(s));
            Assert.IsFalse(DustSheets.TakeNote(s));
            s.SheetsNoteShown = false;
            s.Sheets.Clear();
            Assert.IsFalse(DustSheets.TakeNote(s), "sem lençol");
        }
    }
}
