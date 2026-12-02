using System;
using System.Threading.Tasks;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Glasswright.Persistence;
using NUnit.Framework;

namespace Glasswright.PlayMode.Tests.Persistence
{
    /// <summary>A11 · o save passa pelo Local Saving do Platform Toolkit de verdade (PC e Editor).</summary>
    public sealed class PlatformToolkitSaveStoreTests
    {
        private PlatformToolkitSaveStore _store;
        private string _slot;

        [SetUp]
        public async Task SetUp()
        {
            _store = await PlatformToolkitSaveStore.CreateLocal();
            _slot = "test-" + Guid.NewGuid().ToString("N");
        }

        [TearDown]
        public async Task TearDown()
        {
            if (_store != null && await _store.Exists(_slot)) await _store.Delete(_slot);
        }

        [Test]
        public async Task Write_ThenRead_ReturnsTheSameBytes()
        {
            var data = new byte[] { 1, 2, 3, 250 };

            Assert.IsFalse(await _store.Exists(_slot));
            await _store.Write(_slot, data);

            Assert.IsTrue(await _store.Exists(_slot));
            CollectionAssert.AreEqual(data, await _store.Read(_slot));
        }

        [Test]
        public async Task Write_Twice_KeepsTheLastSave()
        {
            await _store.Write(_slot, new byte[] { 1 });
            await _store.Write(_slot, new byte[] { 2, 3 });

            CollectionAssert.AreEqual(new byte[] { 2, 3 }, await _store.Read(_slot));
        }

        [Test]
        public async Task Delete_RemovesTheSave()
        {
            await _store.Write(_slot, new byte[] { 1 });

            await _store.Delete(_slot);

            Assert.IsFalse(await _store.Exists(_slot));
        }

        [Test]
        public async Task SaveService_SaveThenLoad_RestoresTheState()
        {
            var service = new SaveService(_store, _slot);
            var s = new GameState { Day = 3, Coins = 145, Panels = PanelsLocation.Crate, CurrentOrder = "E02" };
            s.Orders["E01"] = OrderStage.Delivered;
            s.Orders["E02"] = OrderStage.Built;
            s.Glass = new GlassState();
            s.Glass.Stock.Set("az", 1.2).Set("cl", 0.4);
            s.DispatchDay["E01"] = 1;

            await service.Save(s);
            var loaded = await service.Load();

            Assert.AreEqual(3, loaded.Day);
            Assert.AreEqual(145, loaded.Coins);
            Assert.AreEqual(PanelsLocation.Crate, loaded.Panels);
            Assert.AreEqual("E02", loaded.CurrentOrder);
            CollectionAssert.AreEqual(new[] { "E01", "E02" }, loaded.Orders.Ids);
            Assert.AreEqual(OrderStage.Built, loaded.Orders["E02"]);
            CollectionAssert.AreEqual(new[] { "az", "cl" }, loaded.Glass.Stock.Families);
            Assert.AreEqual(1.2, loaded.Glass.Stock.Get("az"));
            Assert.AreEqual(1, loaded.DispatchDay["E01"]);
        }
    }
}
