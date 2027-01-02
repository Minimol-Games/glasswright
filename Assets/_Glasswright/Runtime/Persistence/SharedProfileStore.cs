using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Glasswright.Core.State;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Glasswright.Persistence
{
    /// <summary>
    /// A11 · lê e grava o <see cref="SharedProfile"/> no espaço "shared" do <see cref="ISaveStore"/>. Um perfil que não abre
    /// não impede o jogo: valem as opções do próprio jogo salvo (HTML: _lerGlobal devolve null).
    /// </summary>
    public sealed class SharedProfileStore
    {
        public const string Slot = "shared";

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        private readonly ISaveStore _store;
        private byte[] _written;

        public SharedProfileStore(ISaveStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>O perfil gravado, ou null se não houver ou não abrir.</summary>
        public async Task<SharedProfile> Load()
        {
            try
            {
                if (!await _store.Exists(Slot)) return null;
                var data = await _store.Read(Slot);
                var profile = JsonConvert.DeserializeObject<SharedProfile>(Utf8.GetString(data), new StringEnumConverter());
                if (profile != null) _written = data;
                return profile;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Grava o perfil, só se mudou desde a última vez.</summary>
        public async Task Save(SharedProfile profile)
        {
            var data = Utf8.GetBytes(JsonConvert.SerializeObject(profile, new StringEnumConverter()));
            if (_written != null && _written.SequenceEqual(data)) return;
            await _store.Write(Slot, data);
            _written = data;
        }
    }
}
