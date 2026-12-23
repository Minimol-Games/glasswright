using Glasswright.Core.House;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// C11 · a pilha de cartas no canto da mesa do correio: até 4 folhas, sem contar a que está no centro.
    /// HTML: correio n.refreshPile (rest = max(0, de.mail.length − (n.sub > 0 ? 1 : 0)); pile[q].visible = q &lt; rest).
    /// </summary>
    public sealed class MailDeskTests
    {
        [TestCase(0, false, 0)]
        [TestCase(1, false, 1)]
        [TestCase(3, false, 3)]
        [TestCase(4, false, 4)]
        [TestCase(7, false, 4)]
        [TestCase(1, true, 0)]
        [TestCase(3, true, 2)]
        [TestCase(0, true, 0)]
        public void PileSheets_MailCount_ShowsAtMostFourWithoutTheOpenLetter(int mail, bool letterOut, int expected)
        {
            Assert.AreEqual(expected, MailDesk.PileSheets(mail, letterOut));
        }
    }
}
