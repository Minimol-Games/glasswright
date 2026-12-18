using Glasswright.Core.State;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>D11 · o que o registro de um tempo deu (HTML: registrarTempo → {novo, anterior, atual}).</summary>
    public sealed class TimeRecordResult
    {
        public TimeRecordResult(bool isNew, TimeRecord previous, TimeRecord current)
        {
            IsNew = isNew;
            Previous = previous;
            Current = current;
        }

        /// <summary>O tempo virou o recorde (HTML: novo).</summary>
        public bool IsNew { get; }

        /// <summary>O recorde de antes, ou null se era o primeiro tempo (HTML: anterior).</summary>
        public TimeRecord Previous { get; }

        /// <summary>O recorde agora (HTML: atual).</summary>
        public TimeRecord Current { get; }
    }
}
