using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// B18 · o fim da demo: com as seis encomendas entregues e o correio lido, a Ada escreve uma última vez, e depois a
    /// cidade acende. HTML: NV.checkEnd e NV.cacoAntesDoFim.
    /// </summary>
    public static class EndingFlow
    {
        public static EndingStep Next(GameState s, IGameContent c)
        {
            if (s.End || !s.MailDone || !GuidanceRules.AllDelivered(s, c)) return EndingStep.None;
            return s.FinalPostcardRead ? EndingStep.Finale : EndingStep.Postcard;
        }

        public static void KeepPostcard(GameState s) => s.FinalPostcardRead = true;

        /// <summary>A demo acaba quando a faixa aparece, antes da cena (HTML: de.fim = !0).</summary>
        public static void Finish(GameState s) => s.End = true;
    }
}
