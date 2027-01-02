using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Glasswright.Core.Achievements;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Glasswright.Persistence.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Persistence.Tests
{
    /// <summary>A11 · os três jogos salvos e o que vale para todos (HTML: espacos, usarEspaco, novoJogo, apagarEspaco).</summary>
    public sealed class SaveSlotsTests
    {
        private static readonly DateTimeOffset Now = new DateTimeOffset(2027, 1, 2, 15, 0, 0, TimeSpan.Zero);

        private readonly HtmlContent _content = HtmlContent.Instance;
        private InMemorySaveStore _store;
        private SaveSlots _slots;

        [SetUp]
        public void SetUp()
        {
            _store = new InMemorySaveStore();
            _slots = new SaveSlots(_store, _content, () => Now);
        }

        private async Task<SaveSession> Played(int slot, int coins)
        {
            var session = await _slots.Open(slot);
            session.State.Coins = coins;
            await session.Flush();
            return session;
        }

        [Test]
        public async Task Summaries_NothingSaved_AreThreeEmptySlots()
        {
            var all = await _slots.Summaries();

            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, all.Select(s => s.Number));
            Assert.IsFalse(all.Any(s => s.Used || s.Unreadable));
            Assert.AreEqual(1, await _slots.LastUsed());
        }

        [Test]
        public async Task Open_SaveFromBeforeTheSlots_IsTheFirstOne()
        {
            await _store.Write("main", SaveSerializer.Default.Serialize(new GameState { Coins = 37 }));

            var first = (await _slots.Summaries())[0];

            Assert.IsTrue(first.Used);
            Assert.IsNull(first.SavedAt);
            Assert.AreEqual(37, (await _slots.Open(1)).State.Coins);
        }

        [Test]
        public async Task Summaries_AfterPlaying_ShowTheGameTheTimeAndTheLastSlot()
        {
            await Played(1, 11);
            await Played(3, 18);

            var all = await _slots.Summaries();

            Assert.AreEqual(11, all[0].State.Coins);
            Assert.IsFalse(all[1].Used);
            Assert.AreEqual(18, all[2].State.Coins);
            Assert.AreEqual(Now, all[2].SavedAt);
            CollectionAssert.AreEqual(new[] { false, false, true }, all.Select(s => s.IsLast));
            Assert.AreEqual(3, await new SaveSlots(_store, _content).LastUsed());
        }

        [Test]
        public async Task StartNew_OverAGame_KeepsItUntilTheNewOneIsWritten()
        {
            await Played(1, 11);
            await Played(2, 18);

            var session = await _slots.StartNew(2);

            Assert.IsTrue(session.IsNew);
            Assert.AreEqual(2, session.Slot);
            Assert.AreEqual(18, (await _slots.Summaries())[1].State.Coins);
            await session.Flush();
            var all = await _slots.Summaries();
            Assert.AreEqual(0, all[1].State.Coins);
            Assert.AreEqual(11, all[0].State.Coins, "os outros jogos ficam");
        }

        [Test]
        public async Task StartNew_OverAnUnreadableSave_KeepsACopy()
        {
            var broken = Encoding.UTF8.GetBytes("isto n\u00E3o \u00E9 um save");
            await _store.Write("slot-2", broken);
            var summary = (await _slots.Summaries())[1];
            Assert.IsTrue(summary.Unreadable);
            Assert.IsFalse(summary.Used);

            await (await _slots.StartNew(2)).Flush();

            CollectionAssert.AreEqual(broken, await _store.Read("slot-2-unreadable-1"));
            Assert.IsTrue((await _slots.Summaries())[1].Used);
        }

        [Test]
        public async Task Erase_LeavesTheOtherGames()
        {
            await Played(1, 11);
            await Played(2, 18);

            await _slots.Erase(2);
            await _slots.Erase(3);

            var all = await _slots.Summaries();
            Assert.IsTrue(all[0].Used);
            Assert.IsFalse(all[1].Used);
        }

        [Test]
        public async Task SharedProfile_GoesToEveryGame_ButCraftAndTableStay()
        {
            var first = await _slots.Open(1);
            first.State.Options[OptionsCatalog.TextSize] = "150";
            first.State.Options["oficio.visita"] = "automatica";
            first.State.Options["mesa.luz"] = "desligada";
            first.State.Shortcuts["girar"] = new System.Collections.Generic.List<string> { "KeyT" };
            first.State.Achievements[AchievementId.FirstLight] = 4;
            await first.Flush();

            var second = (await _slots.StartNew(2)).State;

            Assert.AreEqual("150", second.Options[OptionsCatalog.TextSize]);
            Assert.AreEqual("completa", second.Options["oficio.visita"]);
            Assert.AreEqual("ligada", second.Options["mesa.luz"]);
            CollectionAssert.AreEqual(new[] { "KeyT" }, second.Shortcuts["girar"]);
            Assert.AreEqual(4, second.Achievements[AchievementId.FirstLight]);
        }

        [Test]
        public async Task SharedProfile_Unreadable_DoesNotStopTheGame()
        {
            await Played(1, 11);
            await _store.Write(SharedProfileStore.Slot, new byte[] { 1, 2 });

            var session = await _slots.Open(await _slots.LastUsed());

            Assert.IsNull(session.LoadError);
            Assert.AreEqual(11, session.State.Coins);
        }

        [Test]
        public async Task SharedProfile_IsWrittenOnlyWhenItChanges()
        {
            var session = await Played(1, 11);
            var writes = _store.Writes;

            await session.Flush();
            Assert.AreEqual(writes + 1, _store.Writes, "s\u00F3 o jogo");

            session.State.Options[OptionsCatalog.TextSize] = "200";
            await session.Flush();
            Assert.AreEqual(writes + 3, _store.Writes);
        }

        [TestCase(0)]
        [TestCase(4)]
        public void NameOf_OutsideTheThree_Throws(int number) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => SaveSlots.NameOf(number));
    }
}
