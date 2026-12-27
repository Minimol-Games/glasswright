using Glasswright.Core.Flow;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>A12 · o vigia repara na segunda leitura ruim seguida (HTML: NV.vigia).</summary>
    public sealed class LockWatchTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        private static GameState WithAnOrphanLetter()
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            s.Orders["E01"] = OrderStage.Letter;
            return s;
        }

        [Test]
        public void Tick_SecondBadReading_Repairs()
        {
            var s = WithAnOrphanLetter();
            var watch = new LockWatch();
            Assert.IsNull(watch.Tick(s, C, false));
            Assert.AreEqual(0, s.Mail.Count);
            var repair = watch.Tick(s, C, false);
            Assert.AreEqual(1, repair.Repaired.Count);
            Assert.AreEqual(1, s.Mail.Count, "a carta voltou ao correio");
            Assert.IsNull(watch.Tick(s, C, false), "consertado");
        }

        [Test]
        public void Tick_BusyHouse_StartsTheCountAgain()
        {
            var s = WithAnOrphanLetter();
            var watch = new LockWatch();
            watch.Tick(s, C, false);
            Assert.IsNull(watch.Tick(s, C, true));
            Assert.IsNull(watch.Tick(s, C, false));
            Assert.IsNotNull(watch.Tick(s, C, false));
        }

        [Test]
        public void Tick_NewGame_IsFine()
        {
            var s = NewGameFactory.Create(C);
            var watch = new LockWatch();
            for (var i = 0; i < 4; i++) Assert.IsNull(watch.Tick(s, C, false));
        }
    }
}
