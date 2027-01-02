using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Persistence
{
    /// <summary>
    /// A11 · os três jogos salvos (HTML: w0 = 3, S6, espacos, usarEspaco, novoJogo({espaco}), apagarEspaco). O primeiro é
    /// o save único de antes, com o mesmo nome. As opções gerais, as teclas e as conquistas valem para os três.
    /// </summary>
    public sealed class SaveSlots
    {
        public const int Count = 3;

        private readonly ISaveStore _store;
        private readonly IGameContent _content;
        private readonly Func<DateTimeOffset> _now;
        private readonly SharedProfileStore _shared;

        public SaveSlots(ISaveStore store, IGameContent content, Func<DateTimeOffset> now = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _now = now ?? (() => DateTimeOffset.Now);
            _shared = new SharedProfileStore(store);
        }

        /// <summary>O nome do espaço no armazenamento.</summary>
        public static string NameOf(int number)
        {
            if (number < 1 || number > Count) throw new ArgumentOutOfRangeException(nameof(number), number, "os espaços vão de 1 a 3");
            return number == 1 ? SaveService.DefaultSlot : "slot-" + number;
        }

        /// <summary>O último espaço jogado; 1 se nenhum foi.</summary>
        public async Task<int> LastUsed() => LastOf(await _shared.Load());

        /// <summary>Os três espaços, na ordem.</summary>
        public async Task<IReadOnlyList<SlotSummary>> Summaries()
        {
            var last = await LastUsed();
            var all = new List<SlotSummary>();
            for (var n = 1; n <= Count; n++)
            {
                GameState state = null;
                DateTimeOffset? savedAt = null;
                var unreadable = false;
                try
                {
                    (state, savedAt) = await ServiceOf(n).LoadWithTime();
                }
                catch (Exception)
                {
                    // HTML: o espaço ilegível aparece vazio.
                    unreadable = true;
                }
                all.Add(new SlotSummary(n, n == last, state, savedAt, unreadable));
            }
            return all;
        }

        /// <summary>Continua o jogo de um espaço, ou começa um novo se ele estiver vazio (HTML: usarEspaco).</summary>
        public async Task<SaveSession> Open(int number) =>
            await SaveSession.Open(ServiceOf(number), _content, _shared, await _shared.Load(), number);

        /// <summary>
        /// Começa um jogo novo num espaço, no lugar do que houver nele (HTML: novoJogo({espaco})). O save antigo só some
        /// quando o jogo novo grava; um que não abre é copiado antes.
        /// </summary>
        public async Task<SaveSession> StartNew(int number) =>
            await SaveSession.StartNew(ServiceOf(number), _content, _shared, await _shared.Load(), number);

        /// <summary>Apaga o jogo de um espaço (HTML: apagarEspaco).</summary>
        public async Task Erase(int number)
        {
            var service = ServiceOf(number);
            if (await service.HasSave()) await service.Delete();
        }

        private SaveService ServiceOf(int number) => new SaveService(_store, NameOf(number), null, _now);

        private static int LastOf(SharedProfile profile) =>
            profile != null && profile.LastSlot >= 1 && profile.LastSlot <= Count ? profile.LastSlot : 1;
    }
}
