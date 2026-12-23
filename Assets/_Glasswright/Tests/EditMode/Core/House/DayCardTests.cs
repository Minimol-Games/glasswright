using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C18, E12 · o cartão do dia e a legenda da manhã (HTML: NV.cartaoDia, NV.manhaLegenda).</summary>
    public sealed class DayCardTests
    {
        [Test]
        public void Mail_CountsOnlyWhatTheMorningBrought_InOrderOfArrival()
        {
            var s = new GameState();
            var old = new MailItem { Kind = MailKind.Order };
            s.Mail.Add(old);
            var before = new List<MailItem>(s.Mail);
            s.Mail.Add(new MailItem { Kind = MailKind.Payment });
            s.Mail.Add(MailItem.LetterFrom("hale"));
            s.Mail.Add(new MailItem { Kind = MailKind.Thanks });
            s.Mail.Add(new MailItem { Kind = MailKind.Payment });
            s.Mail.Add(MailItem.LetterFrom("catalogo"));
            s.Mail.Add(MailItem.LetterFrom("bath"));
            s.Mail.Add(new MailItem { Kind = MailKind.Ada });

            var got = DayCard.Mail(s, before).Select(p => $"{p.Key}:{p.Value}").ToArray();
            CollectionAssert.AreEqual(new[] { "Payment:2", "Card:2", "Record:1", "Letter:1" }, got);
        }

        [Test]
        public void CartInTheYard_OnlyWithCargo()
        {
            var s = new GameState();
            Assert.IsFalse(DayCard.CartInTheYard(s));
            s.Glass = new GlassState { Cargo = new GlassAmounts().Set("az", 0.5) };
            Assert.IsTrue(DayCard.CartInTheYard(s));
        }

        [Test]
        public void Morning_WithAndWithoutMail_AndTheBathLetterOnTheFreeDay()
        {
            var c = HtmlContent.Instance;
            var s = new GameState { Beat = 1 };
            Assert.AreEqual(MorningCaption.NewMorning, DayCard.Morning(s, c));
            s.Mail.Add(new MailItem { Kind = MailKind.Order });
            Assert.AreEqual(MorningCaption.NewMorningWithMail, DayCard.Morning(s, c));
            s.Beat = 2;
            Assert.AreEqual(MorningCaption.FreeDayBathLetter, DayCard.Morning(s, c), "batida 2 é dia livre");
        }
    }
}
