using Glasswright.Core.Calendar;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Calendar
{
    /// <summary>B01 · "amanhã" vira "segunda" na sexta (HTML: NV.fds).</summary>
    public sealed class WeekendWordingTests
    {
        private const int Thursday = 2;
        private const int Friday = 3;

        [Test]
        public void Apply_NotFriday_KeepsTheText()
        {
            Assert.AreEqual("O carteiro volta amanhã às nove.", WeekendWording.Apply("O carteiro volta amanhã às nove.", "pt-BR", Thursday));
        }

        [TestCase("pt-BR", "Amanhã cedo. O carteiro volta amanhã.", "Segunda cedo. O carteiro volta segunda.")]
        [TestCase("en", "Tomorrow early. The postman is back tomorrow.", "On Monday early. The postman is back on Monday.")]
        [TestCase("es", "Mañana temprano. Vuelve mañana, por la mañana.", "El lunes temprano. Vuelve el lunes, por la mañana.")]
        public void Apply_Friday_SaysMonday(string language, string text, string expected)
        {
            Assert.AreEqual(expected, WeekendWording.Apply(text, language, Friday));
        }
    }
}
