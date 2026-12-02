using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// B17 · relógio do ócio: chamado uma vez por segundo pela casa. Com nada pendente, a 1ª manhã livre (batida 2)
    /// sugere a galeria depois de 2 s; depois, 90 s parado lembram que há o que fazer, 1 por dia e 3 no jogo.
    /// Os segundos parados não vão para o save (no HTML, NV.ocioT também não). HTML: setInterval 1 s (L24406).
    /// </summary>
    public sealed class IdleWatch
    {
        private const int FreeMorningSeconds = 2;
        private const int ReminderSeconds = 90;
        private const int MaxReminders = 3;

        /// <summary>Segundos seguidos com nada pendente (NV.ocioT).</summary>
        public int Seconds { get; private set; }

        /// <summary>
        /// Nada pendente: a folha já pode virar e não há encomenda em produção, carta, charrete carregada, prancha da
        /// galeria na mesa nem a demo acabada. HTML: NV.nadaPendente (L24300).
        /// </summary>
        public static bool NothingPending(GameState s, IGameContent c) =>
            TurnUnlocked(s)
            && !OrderFlow.HasActiveOrder(s)
            && s.Mail.Count == 0
            && !(s.Glass?.Cargo != null && s.Glass.Cargo.Count > 0)
            && s.ActiveBoard == null
            && !(GuidanceRules.AllDelivered(s, c) && s.End);

        /// <summary>
        /// Um segundo do relógio. <paramref name="sceneBusy"/> é o que só a apresentação sabe (fora da casa, troca de
        /// cômodo, tela, pausa, texto sendo lido, banner); o lençol cobrindo antes do fim do tutorial é regra daqui.
        /// </summary>
        public IdleReminder Tick(GameState s, IGameContent c, bool sceneBusy)
        {
            if (sceneBusy || (s.Sheets.Values.Any(v => v != 0) && s.Ftue < 2) || !NothingPending(s, c))
            {
                Seconds = 0;
                return IdleReminder.None;
            }

            Seconds++;
            if (!s.IdleFirstShown && GuidanceRules.IsFreeDay(s, c) && s.Beat == 2 && Seconds >= FreeMorningSeconds)
            {
                s.IdleFirstShown = true;
                s.IdleDay = s.Day;
                Seconds = 0;
                return IdleReminder.FreeMorning;
            }
            if (Seconds >= ReminderSeconds && s.IdleReminders < MaxReminders && s.IdleDay != s.Day)
            {
                s.IdleReminders++;
                s.IdleDay = s.Day;
                Seconds = 0;
                return IdleReminder.NothingPending;
            }
            return IdleReminder.None;
        }

        // A folha só vira depois da primeira entrega. HTML: NV.virarLiberado (L23252).
        private static bool TurnUnlocked(GameState s) =>
            (s.Beat ?? 0) >= 1 || s.Day > 1 || s.Orders.Ids.Any(id => s.Orders[id] == OrderStage.Delivered);
    }
}
