using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// B16 · Ofício, "A casa faz": a única porta para uma etapa não ser jogada é a opção da aba Ofício. Na 2ª vez que
    /// uma estação é completada, a Ada ensina o atalho num bilhete, uma vez no jogo. HTML: NV.oficio/NV.auto (L1989)
    /// e NV.rep (L2026). A linha curta da etapa feita pela casa (NV.ETAPA) é texto da apresentação.
    /// </summary>
    public static class CraftFlow
    {
        /// <summary>
        /// A casa faz a etapa: caixote (v10 C2) e pano (v10.1) sempre; as outras só com a opção "A casa faz".
        /// HTML: NV.auto.
        /// </summary>
        public static bool IsAuto(GameState s, CraftStage stage) =>
            stage == CraftStage.Crate || stage == CraftStage.Cloth || s.AutoStages.Contains(stage);

        /// <summary>
        /// Conta mais uma vez que a etapa foi completada. Devolve true quando é a hora do bilhete da Ada (2ª visita,
        /// medição, instalação ou cavalete, e o bilhete ainda não saiu). HTML: NV.rep.
        /// </summary>
        public static bool Repeat(GameState s, CraftStage stage)
        {
            var key = stage.ToString();
            s.StageRepeats.TryGetValue(key, out var n);
            s.StageRepeats[key] = ++n;
            if (!HasNote(stage) || n != 2 || s.CraftNoteShown) return false;
            s.CraftNoteShown = true;
            return true;
        }

        /// <summary>
        /// A cena não estava livre para o bilhete (4 s depois): desfaz, e a próxima vez que a etapa for completada pede
        /// de novo. HTML: o ramo else do Bt(4, …) em NV.rep.
        /// </summary>
        public static void NoteDeferred(GameState s, CraftStage stage)
        {
            s.StageRepeats[stage.ToString()] = 1;
            s.CraftNoteShown = false;
        }

        // HTML: GWnomeRep só tem vis, med, inst e cav.
        private static bool HasNote(CraftStage stage) =>
            stage == CraftStage.Visit || stage == CraftStage.Measure || stage == CraftStage.Install || stage == CraftStage.Easel;
    }
}
