using System.Collections.Generic;
using Glasswright.Core.State;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D11 · o que o painel do fim da mesa mostra (HTML: ua e ds): o vitral, o corte e as peças; o tempo com "sem
    /// ajuda" ou "com ajuda"; a linha do recorde; e o selo de latão, se o vitral tem. Registrar o tempo é parte de
    /// montar o painel, como no ds.
    /// </summary>
    public sealed class TableEndSummary
    {
        /// <summary>O painel abre isto depois do fim do polimento, em segundos (HTML: cs, setTimeout(…, 650)).</summary>
        public const double Delay = .65;

        private TableEndSummary(string glassId, string cut, int pieces, double seconds, bool noHelp,
            IReadOnlyList<string> aids, TimeRecordResult result, bool sealed_)
        {
            GlassId = glassId;
            Cut = cut;
            Pieces = pieces;
            Seconds = seconds;
            NoHelp = noHelp;
            Aids = aids;
            Result = result;
            Sealed = sealed_;
        }

        /// <summary>O vitral (HTML: t.id).</summary>
        public string GlassId { get; }

        /// <summary>O corte, id do HTML (HTML: r).</summary>
        public string Cut { get; }

        /// <summary>As peças da mesa (HTML: v.pecas.length).</summary>
        public int Pieces { get; }

        /// <summary>O tempo desta mesa, em segundos (HTML: h1).</summary>
        public double Seconds { get; }

        /// <summary>Montado sem ajuda (HTML: !F1.size).</summary>
        public bool NoHelp { get; }

        /// <summary>As ajudas usadas, na ordem (HTML: F1, o title do "com ajuda").</summary>
        public IReadOnlyList<string> Aids { get; }

        /// <summary>O registro do tempo (HTML: F).</summary>
        public TimeRecordResult Result { get; }

        /// <summary>O vitral tem o selo de latão (HTML: f.selo(t.id)).</summary>
        public bool Sealed { get; }

        /// <summary>Qual linha do recorde vai (HTML: F.novo && F.anterior, F.novo, ou o recorde de pé).</summary>
        public RecordLine Line => Result.IsNew
            ? Result.Previous != null ? RecordLine.NewRecord : RecordLine.FirstTime
            : RecordLine.Standing;

        /// <summary>
        /// O tempo da linha: o recorde de antes no recorde novo, nenhum no primeiro tempo e o recorde de pé no resto
        /// (HTML: t3(F.anterior.t) e t3(F.atual.t)).
        /// </summary>
        public int? LineSeconds => Line == RecordLine.NewRecord ? Result.Previous.Seconds
            : Line == RecordLine.Standing ? Result.Current.Seconds : (int?)null;

        /// <summary>O recorde de pé foi sem ajuda (HTML: F.atual.semAjuda).</summary>
        public bool LineNoHelp => Line == RecordLine.Standing && Result.Current.NoHelp;

        /// <summary>
        /// Registra o tempo do <paramref name="timer"/> na chave da mesa e monta o painel (HTML: ds).
        /// </summary>
        public static TableEndSummary Register(GameState state, string glassId, string cut, int pieces,
            TableTimer timer)
        {
            var result = BenchRecords.RegisterTime(state, BenchRecords.Key(glassId, cut, pieces), timer.Seconds,
                timer.NoHelp);
            return new TableEndSummary(glassId, cut, pieces, timer.Seconds, timer.NoHelp, timer.Aids, result,
                state.Seals.ContainsKey(glassId));
        }
    }
}
