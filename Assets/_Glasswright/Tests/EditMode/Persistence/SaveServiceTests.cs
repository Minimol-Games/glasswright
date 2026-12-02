using System.Text;
using System.Threading.Tasks;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Glasswright.Persistence.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Persistence.Tests
{
    /// <summary>A11 · o serviço de save grava e lê o estado inteiro por um <see cref="ISaveStore"/>.</summary>
    public sealed class SaveServiceTests
    {
        [Test]
        public async Task Load_NoSave_ReturnsNull()
        {
            var service = new SaveService(new InMemorySaveStore());

            Assert.IsFalse(await service.HasSave());
            Assert.IsNull(await service.Load());
        }

        [Test]
        public async Task Save_ThenLoad_ReturnsTheSameState()
        {
            var store = new InMemorySaveStore();
            var service = new SaveService(store);
            var s = StateFiller.Filled();

            await service.Save(s);
            var loaded = await service.Load();

            Assert.IsTrue(await service.HasSave());
            Assert.AreEqual(1, store.Writes);
            Assert.AreEqual(StateDump.Of(s).ToString(), StateDump.Of(loaded).ToString());
        }

        [Test]
        public async Task Delete_AfterSave_LeavesNoSave()
        {
            var service = new SaveService(new InMemorySaveStore());
            await service.Save(new GameState());

            await service.Delete();

            Assert.IsFalse(await service.HasSave());
        }

        [Test]
        public async Task Slots_AreIndependent()
        {
            var store = new InMemorySaveStore();
            await new SaveService(store, "a").Save(new GameState { Coins = 11 });
            await new SaveService(store, "b").Save(new GameState { Coins = 18 });

            Assert.AreEqual(11, (await new SaveService(store, "a").Load()).Coins);
            Assert.AreEqual(18, (await new SaveService(store, "b").Load()).Coins);
        }

        [TestCase("")]
        [TestCase("Main")]
        [TestCase("save.json")]
        public void Constructor_SlotOutsidePlatformToolkitNames_Throws(string slot)
        {
            Assert.Throws<System.ArgumentException>(() => new SaveService(new InMemorySaveStore(), slot));
        }

        [Test]
        public void Demo_SavedAndReloadedAfterEveryStep_EndsWith595()
        {
            // CONVENCOES §8: salvar e recarregar em cada passo sem perda (aqui a demo inteira, dias 1–10).
            var store = new InMemorySaveStore();
            var service = new SaveService(store);

            var s = ScriptedPlayer.PlayDemo(HtmlContent.Instance, new StringBuilder(), state =>
            {
                service.Save(state).GetAwaiter().GetResult();
                return service.Load().GetAwaiter().GetResult();
            });

            Assert.Greater(store.Writes, 50);
            Assert.AreEqual(10, s.Day);
            Assert.AreEqual(595, s.Coins);
        }
    }
}
