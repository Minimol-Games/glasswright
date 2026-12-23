using System.Text.RegularExpressions;

namespace Glasswright.Core.Calendar
{
    /// <summary>
    /// Na sexta, "amanhã" vira "segunda" nos textos já traduzidos (B01; HTML: NV.fds, com as mesmas trocas por língua).
    /// </summary>
    public static class WeekendWording
    {
        private static readonly Regex EnUpper = new Regex(@"\bTomorrow\b");
        private static readonly Regex EnLower = new Regex(@"\btomorrow\b");
        private static readonly Regex EsUpper = new Regex(@"^Mañana");
        private static readonly Regex EsLower = new Regex(@"(?<!la )mañana");

        /// <summary>
        /// O texto com a troca quando <paramref name="day"/> é sexta. <paramref name="language"/> é o código da língua
        /// ("en", "es"; qualquer outro é português).
        /// </summary>
        public static string Apply(string text, string language, int day)
        {
            if (text == null || !CalendarRules.IsFriday(day)) return text;
            if (language == "en") return EnLower.Replace(EnUpper.Replace(text, "On Monday"), "on Monday");
            if (language == "es") return EsLower.Replace(EsUpper.Replace(text, "El lunes"), "el lunes");
            return text.Replace("Amanhã", "Segunda").Replace("amanhã", "segunda");
        }
    }
}
