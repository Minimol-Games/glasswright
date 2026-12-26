using System;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// A11, A12 · o que se acerta ao continuar um jogo salvo, antes de a casa abrir. HTML: os embrulhos de NV.load
    /// (vidInit, discosInit, beatMigra, a incoerência que vira arruma("carga")) e NV.boot.
    /// </summary>
    public static class ResumeFlow
    {
        // HTML: de.sheets.cav, o lençol da estante de pranchas.
        private const string RackSheet = "cav";

        public static void Resume(GameState s, IGameContent c)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            GlassFlow.Init(s, c);
            RecordsFlow.Init(s);
            // HTML: NV.load (v8 F-01): só arruma quando há o que arrumar.
            if (GuidanceRules.Incoherences(s, c).Count > 0) RepairFlow.Repair(s, c);

            // HTML: NV.boot. O caixote pela metade recomeça com os painéis no cavalete do pátio.
            if (s.Panels == PanelsLocation.Crate) s.Panels = PanelsLocation.Yard;
            if (s.Panels == PanelsLocation.Table) s.Sheets.Remove(RackSheet);
        }
    }
}
