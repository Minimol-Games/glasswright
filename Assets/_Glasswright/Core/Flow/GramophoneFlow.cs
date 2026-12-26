using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// C17 · o disco no prato e a agulha. Na v10.3 o jogo começa com o disco da casa tocando e a corda dada
    /// (NV.discSync), e nada esvazia o prato nem tira a corda de vez: os passos "escolher com o prato vazio" e "dar a
    /// primeira corda" do HTML não acontecem. HTML: ln("vitrola") n.choose e a.arm, NV.playDisc.
    /// </summary>
    public static class GramophoneFlow
    {
        /// <summary>Dá para trocar para este disco: é da oficina, não é o do prato e a agulha está nele (HTML: n.step === 3).</summary>
        public static bool CanChoose(GameState s, string recordId) =>
            s.RecordPlaying && s.RecordOnPlatter != recordId && RecordsFlow.Owns(s, recordId);

        /// <summary>Troca o disco do prato e já pousa a agulha.</summary>
        public static bool Choose(GameState s, string recordId)
        {
            if (!CanChoose(s, recordId)) return false;
            s.RecordOnPlatter = recordId;
            return true;
        }

        /// <summary>Do catálogo: põe um disco da oficina no prato e pousa a agulha, esteja ela onde estiver (E04; HTML: tocar).</summary>
        public static bool Play(GameState s, string recordId)
        {
            if (!RecordsFlow.Owns(s, recordId)) return false;
            s.RecordOnPlatter = recordId;
            s.RecordPlaying = true;
            return true;
        }

        /// <summary>Levantar a agulha: o disco fica no prato e a música para.</summary>
        public static bool LiftNeedle(GameState s)
        {
            if (!s.RecordPlaying) return false;
            s.RecordPlaying = false;
            return true;
        }

        /// <summary>Pousar a agulha no disco do prato.</summary>
        public static bool LowerNeedle(GameState s)
        {
            if (s.RecordPlaying) return false;
            s.RecordPlaying = true;
            return true;
        }
    }
}
