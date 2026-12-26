using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Glasswright.Persistence.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Persistence.Tests
{
    /// <summary>A11 · abrir a partida (nova, salva ou com o save ilegível) e gravar sem perder nada.</summary>
    public sealed class SaveSessionTests
    {
        private readonly HtmlContent _content = HtmlContent.Instance;

        [Test]
        public async Task Open_NoSave_StartsANewGame()
        {
            var session = await SaveSession.Open(new SaveService(new InMemorySaveStore()), _content);

            Assert.IsTrue(session.IsNew);
            Assert.IsTrue(session.CanSave);
            Assert.AreEqual(1, session.State.Day);
            Assert.AreEqual(1, session.State.Mail.Count, "a carta da Ada");
            Assert.AreEqual(5, session.State.Sheets.Count, "os lençóis");
        }

        [Test]
        public async Task Open_AfterAFlush_ContinuesTheSameGame()
        {
            var store = new InMemorySaveStore();
            var first = await SaveSession.Open(new SaveService(store), _content);
            first.State.Coins = 42;
            first.State.Mail.Clear();
            await first.Flush();

            var second = await SaveSession.Open(new SaveService(store), _content);

            Assert.IsFalse(second.IsNew);
            Assert.AreEqual(42, second.State.Coins);
            Assert.AreEqual(0, second.State.Mail.Count, "a carta lida não volta");
        }

        [Test]
        public async Task Open_CrateHalfPacked_GoesBackToTheYard()
        {
            // HTML: NV.boot → de.panels === "caixote" && (de.panels = "patio").
            var store = new InMemorySaveStore();
            var s = (await SaveSession.Open(new SaveService(store), _content)).State;
            s.CurrentOrder = "E01";
            s.Accepted = s.Measured = s.Built = s.Lit = true;
            s.Orders["E01"] = OrderStage.Built;
            s.Panels = PanelsLocation.Crate;
            await new SaveService(store).Save(s);

            var again = await SaveSession.Open(new SaveService(store), _content);

            Assert.IsNull(again.LoadError);
            Assert.AreEqual(PanelsLocation.Yard, again.State.Panels);
        }

        [Test]
        public async Task Open_UnreadableSave_IsSetAside_BeforeTheNewGameWrites()
        {
            var store = new InMemorySaveStore();
            var broken = Encoding.UTF8.GetBytes("isto não é um save");
            await store.Write(SaveService.DefaultSlot, broken);

            var session = await SaveSession.Open(new SaveService(store), _content);
            await session.Flush();

            Assert.IsTrue(session.IsNew);
            Assert.IsInstanceOf<SaveFormatException>(session.LoadError);
            CollectionAssert.AreEqual(broken, await store.Read("main-unreadable-1"));
            Assert.IsFalse((await SaveSession.Open(new SaveService(store), _content)).IsNew);

            await store.Write(SaveService.DefaultSlot, new byte[] { 1 });
            await SaveSession.Open(new SaveService(store), _content);
            CollectionAssert.AreEqual(broken, await store.Read("main-unreadable-1"), "a primeira cópia fica");
            CollectionAssert.AreEqual(new byte[] { 1 }, await store.Read("main-unreadable-2"));
        }

        [Test]
        public async Task Open_SaveThatCannotBeRead_NeverWritesOverIt()
        {
            var store = new SlowStore { FailRead = true };
            var session = await SaveSession.Open(new SaveService(store), _content);

            await session.Flush();

            Assert.IsFalse(session.CanSave);
            Assert.AreEqual(0, store.Written.Count);
        }

        [Test]
        public async Task Requests_DuringAWrite_BecomeOneWriteWithTheLastState()
        {
            var store = new SlowStore();
            var session = await SaveSession.Open(new SaveService(store), _content);
            session.Tick();
            Assert.AreEqual(0, store.Written.Count, "sem pedido, nada grava");

            session.State.Coins = 1;
            session.Request();
            session.Tick();
            session.State.Coins = 2;
            session.Request();
            session.Tick();
            session.State.Coins = 3;
            var done = session.Flush();
            Assert.AreEqual(1, store.Written.Count);
            store.Release();
            while (store.Written.Count < 2) await Task.Yield();
            store.Release();
            await done;

            Assert.AreEqual(2, store.Written.Count);
            Assert.AreEqual(1, SaveSerializer.Default.Deserialize(store.Written[0]).Coins);
            Assert.AreEqual(3, SaveSerializer.Default.Deserialize(store.Written[1]).Coins);
        }

        [Test]
        public async Task FailedWrite_IsReported_AndTheNextRequestTriesAgain()
        {
            var store = new SlowStore { FailWrite = true };
            var session = await SaveSession.Open(new SaveService(store), _content);
            Exception error = null;
            session.SaveFailed += e => error = e;

            await session.Flush();
            Assert.IsNotNull(error);

            store.FailWrite = false;
            var done = session.Flush();
            store.Release();
            await done;
            Assert.AreEqual(1, store.Written.Count);
        }

        /// <summary>Um armazenamento cujas gravações só acabam quando o teste manda.</summary>
        private sealed class SlowStore : ISaveStore
        {
            private readonly Queue<TaskCompletionSource<bool>> _pending = new Queue<TaskCompletionSource<bool>>();

            public List<byte[]> Written { get; } = new List<byte[]>();
            public bool FailRead { get; set; }
            public bool FailWrite { get; set; }

            public Task<bool> Exists(string slot) => Task.FromResult(FailRead);

            public Task<byte[]> Read(string slot) => Task.FromException<byte[]>(new InvalidOperationException("disco"));

            public Task Write(string slot, byte[] data)
            {
                if (FailWrite) return Task.FromException(new InvalidOperationException("disco cheio"));
                Written.Add(data);
                var t = new TaskCompletionSource<bool>();
                _pending.Enqueue(t);
                return t.Task;
            }

            public Task Delete(string slot) => Task.CompletedTask;

            public void Release() => _pending.Dequeue().SetResult(true);
        }
    }
}
