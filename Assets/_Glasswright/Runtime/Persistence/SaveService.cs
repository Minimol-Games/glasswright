using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Glasswright.Core.State;

namespace Glasswright.Persistence
{
    /// <summary>
    /// Salva e carrega o <see cref="GameState"/> inteiro num espaço do <see cref="ISaveStore"/> (A11). Quem chama decide
    /// quando: os pontos de save do HTML (fim de etapa, virar o dia, compras, opções) e ao sair/pausar.
    /// </summary>
    public sealed class SaveService
    {
        public const string DefaultSlot = "main";

        private readonly ISaveStore _store;
        private readonly string _slot;
        private readonly SaveSerializer _serializer;

        public SaveService(ISaveStore store, string slot = DefaultSlot, SaveSerializer serializer = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            // O Platform Toolkit só aceita nomes de save ^[-a-z0-9]+$; falha aqui, e não na primeira gravação.
            if (string.IsNullOrEmpty(slot) || !Regex.IsMatch(slot, "^[-a-z0-9]+$"))
                throw new ArgumentException("nome de espaço inválido (use [-a-z0-9]+): " + slot, nameof(slot));
            _slot = slot;
            _serializer = serializer ?? SaveSerializer.Default;
        }

        public Task<bool> HasSave() => _store.Exists(_slot);

        public Task Save(GameState state) => _store.Write(_slot, _serializer.Serialize(state));

        /// <summary>O estado salvo, ou null se não houver save. Save ilegível lança <see cref="SaveFormatException"/>.</summary>
        public async Task<GameState> Load()
        {
            if (!await _store.Exists(_slot)) return null;
            return _serializer.Deserialize(await _store.Read(_slot));
        }

        public Task Delete() => _store.Delete(_slot);
    }
}
