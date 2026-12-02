using System.Collections.Generic;
using System.Threading.Tasks;

namespace Glasswright.Persistence.Tests.Support
{
    /// <summary>Guarda os saves na memória; conta as gravações para os testes.</summary>
    public sealed class InMemorySaveStore : ISaveStore
    {
        private readonly Dictionary<string, byte[]> _slots = new Dictionary<string, byte[]>();

        public int Writes { get; private set; }

        public Task<bool> Exists(string slot) => Task.FromResult(_slots.ContainsKey(slot));

        public Task<byte[]> Read(string slot) => Task.FromResult((byte[])_slots[slot].Clone());

        public Task Write(string slot, byte[] data)
        {
            _slots[slot] = (byte[])data.Clone();
            Writes++;
            return Task.CompletedTask;
        }

        public Task Delete(string slot)
        {
            _slots.Remove(slot);
            return Task.CompletedTask;
        }
    }
}
