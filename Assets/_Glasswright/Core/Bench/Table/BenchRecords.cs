using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D11 · os recordes de tempo e o selo de latão do Desafio (HTML: f.registrarTempo, f.selar, f.selo,
    /// f.mesaDesafio, f.economia).
    /// </summary>
    public static class BenchRecords
    {
        /// <summary>O aviso do selo sai depois disto, em segundos (HTML: ns, setTimeout(…, 900)).</summary>
        public const double SealNoticeDelay = .9;

        /// <summary>A chave do recorde: vitral, corte e o total de peças da mesa (HTML: `${t.id}|${r}|${v.pecas.length}`).</summary>
        public static string Key(string glassId, string cut, int pieces) => glassId + "|" + cut + "|" + pieces;

        /// <summary>
        /// Registra o tempo <paramref name="seconds"/> na chave (HTML: registrarTempo): vira recorde se não havia ou se é
        /// menor; senão, feito sem ajuda sobre um recorde com ajuda, guarda o melhor tempo sem ajuda. Os segundos
        /// arredondam como o Math.round do JS.
        /// </summary>
        public static TimeRecordResult RegisterTime(GameState state, string key, double seconds, bool noHelp)
        {
            state.Records.TryGetValue(key, out var r);
            var rounded = (int)math.floor(seconds + .5);
            var isNew = r == null || seconds < r.Seconds;
            if (isNew)
                state.Records[key] = new TimeRecord { Seconds = rounded, NoHelp = noHelp, Day = state.Day };
            else if (noHelp && !r.NoHelp && seconds <= (r.NoHelpSeconds ?? double.PositiveInfinity))
                r.NoHelpSeconds = rounded;
            return new TimeRecordResult(isNew, r, state.Records[key]);
        }

        /// <summary>Põe o selo de latão no vitral; false se ele já tinha (HTML: selar).</summary>
        public static bool Seal(GameState state, string glassId, string cut)
        {
            if (state.Seals.ContainsKey(glassId)) return false;
            state.Seals[glassId] = new SealRecord { Cut = cut, Day = state.Day };
            return true;
        }

        /// <summary>
        /// A mesa é o Desafio de verdade: o nível Desafio com todas as opções da mesa nos valores dele (HTML:
        /// mesaDesafio, n4.every(opcoes[a] === M0[a].desafio)).
        /// </summary>
        public static bool IsChallengeTable(GameState state, IGameContent content) =>
            state.TableLevel == TableLevel.Challenge && content.Options
                .Where(o => o.Scope == OptionScope.Table)
                .All(o => state.Options.TryGetValue(o.Id, out var v) &&
                          o.TableValues.TryGetValue(TableLevel.Challenge, out var c) && v == c);

        /// <summary>O jogo conta recordes em vez de xelins: o jeito Purista (HTML: economia === "recordes").</summary>
        public static bool CountsRecords(GameState state) => OptionsFlow.IsPurist(state);
    }
}
