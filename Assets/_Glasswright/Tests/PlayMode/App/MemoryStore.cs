using System.Collections.Generic;
using System.Threading.Tasks;
using Glasswright.Persistence;

namespace Glasswright.PlayMode.Tests.App
{
    /// <summary>A11 · o save na memória: os testes que entram pela cena Boot nunca tocam no de quem joga.</summary>
    internal sealed class MemoryStore : ISaveStore
    {
        private readonly Dictionary<string, byte[]> _slots = new Dictionary<string, byte[]>();

        public int Writes { get; private set; }

        public Task<bool> Exists(string slot) => Task.FromResult(_slots.ContainsKey(slot));

        public Task<byte[]> Read(string slot) => Task.FromResult(_slots[slot]);

        public Task Write(string slot, byte[] data)
        {
            _slots[slot] = data;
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
