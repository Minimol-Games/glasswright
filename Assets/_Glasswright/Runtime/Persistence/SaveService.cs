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
        private readonly Func<DateTimeOffset> _now;

        public SaveService(ISaveStore store, string slot = DefaultSlot, SaveSerializer serializer = null,
            Func<DateTimeOffset> now = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            // O Platform Toolkit só aceita nomes de save ^[-a-z0-9]+$; falha aqui, e não na primeira gravação.
            if (string.IsNullOrEmpty(slot) || !Regex.IsMatch(slot, "^[-a-z0-9]+$"))
                throw new ArgumentException("nome de espaço inválido (use [-a-z0-9]+): " + slot, nameof(slot));
            _slot = slot;
            _serializer = serializer ?? SaveSerializer.Default;
            _now = now ?? (() => DateTimeOffset.Now);
        }

        public Task<bool> HasSave() => _store.Exists(_slot);

        public Task Save(GameState state) => _store.Write(_slot, _serializer.Serialize(state, _now()));

        /// <summary>O estado salvo, ou null se não houver save. Save ilegível lança <see cref="SaveFormatException"/>.</summary>
        public async Task<GameState> Load() => (await LoadWithTime()).state;

        /// <summary>O mesmo que <see cref="Load"/>, com a hora da gravação.</summary>
        public async Task<(GameState state, DateTimeOffset? savedAt)> LoadWithTime()
        {
            if (!await _store.Exists(_slot)) return (null, null);
            var state = _serializer.Deserialize(await _store.Read(_slot), out var savedAt);
            return (state, savedAt);
        }

        /// <summary>
        /// Copia o save que não abriu para o primeiro espaço livre "{espaço}-unreadable-N", para o jogo novo não o apagar.
        /// Falso se nem a cópia deu certo.
        /// </summary>
        public async Task<bool> TrySetAside()
        {
            try
            {
                var data = await _store.Read(_slot);
                for (var n = 1; ; n++)
                {
                    var copy = _slot + "-unreadable-" + n;
                    if (await _store.Exists(copy)) continue;
                    await _store.Write(copy, data);
                    return true;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        public Task Delete() => _store.Delete(_slot);
    }
}
