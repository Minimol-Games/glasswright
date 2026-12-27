using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// A12 · o vigia de travas: chamado a cada 3 s pela casa. Duas leituras ruins seguidas (sem saída ou com
    /// incoerência) chamam o auto-reparo. HTML: NV.vigia.
    /// </summary>
    public sealed class LockWatch
    {
        /// <summary>Segundos entre duas leituras (HTML: setInterval 3000).</summary>
        public const float Interval = 3;

        private const int BadReadings = 2;

        private int _bad;

        /// <summary>Uma leitura. Com a casa ocupada a conta volta a zero. Devolve o reparo feito, ou null.</summary>
        public RepairResult Tick(GameState s, IGameContent c, bool sceneBusy)
        {
            var bad = !sceneBusy && (GuidanceRules.Exits(s, c).Count == 0 || GuidanceRules.Incoherences(s, c).Count > 0);
            _bad = bad ? _bad + 1 : 0;
            if (_bad < BadReadings) return null;
            _bad = 0;
            return RepairFlow.Repair(s, c);
        }
    }
}
