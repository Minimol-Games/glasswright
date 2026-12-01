using System;
using Unity.Mathematics;

namespace Glasswright.Core.Calendar
{
    /// <summary>
    /// B01 · calendário da demo: o dia 1 é quarta-feira, 3 de abril de 1907, e sábados e domingos são pulados.
    /// Os textos ("3 de abril", "quarta-feira, 3 de abril de 1907") ficam com a localização.
    /// </summary>
    public static class CalendarRules
    {
        /// <summary>Data do dia 1. HTML: NV.dataD (new Date(1907, 3, 3)).</summary>
        public static readonly DateTime FirstDay = new DateTime(1907, 4, 3);

        /// <summary>
        /// Data do dia de jogo: anda dia a dia a partir do dia 1, contando só dias úteis.
        /// HTML: app.js NV.dataD (L1581): n = max(0, (dia || 1) − 1); soma 1 dia e desconta n se não é sáb/dom.
        /// </summary>
        public static DateTime DateOfDay(int day)
        {
            var date = FirstDay;
            var remaining = math.max(0, (day == 0 ? 1 : day) - 1);
            while (remaining > 0)
            {
                date = date.AddDays(1);
                if (date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday) remaining--;
            }
            return date;
        }

        /// <summary>Hoje é sexta: "amanhã" vira "na segunda". HTML: NV.sextaHoje / NV.fds.</summary>
        public static bool IsFriday(int day) => DateOfDay(day).DayOfWeek == DayOfWeek.Friday;

        /// <summary>O dia é uma segunda que vem depois de um fim de semana (ganha a linha FDS). HTML: NV.fdsLinha.</summary>
        public static bool FollowsWeekend(int day) => day > 1 && DateOfDay(day).DayOfWeek == DayOfWeek.Monday;

        /// <summary>Primeira segunda-feira da demo; base da rotação das frases de fim de semana.</summary>
        public static readonly DateTime FirstMonday = new DateTime(1907, 4, 8);

        /// <summary>
        /// Qual frase de fim de semana mostrar no cartão do dia (−1 se o dia não vem de fim de semana):
        /// semanas desde 8/4/1907, módulo o número de frases. HTML: app.js NV.fdsLinha (L1605).
        /// </summary>
        public static int WeekendLineIndex(int day, int lineCount)
        {
            if (!FollowsWeekend(day) || lineCount <= 0) return -1;
            // Math.round do JS = math.floor(x + 0.5) (CONVENCOES §5)
            var weeks = (int)math.floor((DateOfDay(day) - FirstMonday).TotalDays / 7 + 0.5);
            return math.max(0, weeks) % lineCount;
        }
    }
}
