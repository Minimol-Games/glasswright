using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>O que o cartão do dia e a manhã dizem depois de virar a folha (C18, E12; HTML: NV.virarDia).</summary>
    public static class DayCard
    {
        /// <summary>
        /// O correio que a manhã trouxe, contado por grupo na ordem em que aparece (HTML: NV.cartaoDia; só o que não
        /// estava em <paramref name="before"/>, NV._mailAntes). A carta da Ada não conta.
        /// </summary>
        public static IReadOnlyList<KeyValuePair<DayCardMail, int>> Mail(GameState s, ICollection<MailItem> before)
        {
            var counts = new List<KeyValuePair<DayCardMail, int>>();
            foreach (var m in s.Mail)
            {
                if (before != null && before.Contains(m)) continue;
                DayCardMail kind;
                switch (m.Kind)
                {
                    case MailKind.Payment: kind = DayCardMail.Payment; break;
                    case MailKind.Package: kind = DayCardMail.Package; break;
                    case MailKind.Postcard: kind = DayCardMail.Postcard; break;
                    case MailKind.Thanks: kind = DayCardMail.Card; break;
                    case MailKind.Order: kind = DayCardMail.OrderLetter; break;
                    case MailKind.Record: kind = DayCardMail.Record; break;
                    case MailKind.Letter:
                        kind = m.LetterId == "catalogo" ? DayCardMail.Record
                            : m.LetterId == "lucy" || m.LetterId == "hale" ? DayCardMail.Card
                            : DayCardMail.Letter;
                        break;
                    default: continue;
                }
                var i = counts.FindIndex(p => p.Key == kind);
                if (i < 0) counts.Add(new KeyValuePair<DayCardMail, int>(kind, 1));
                else counts[i] = new KeyValuePair<DayCardMail, int>(kind, counts[i].Value + 1);
            }
            return counts;
        }

        /// <summary>A charrete do Sr. Tobin está no pátio com vidro (HTML: de.vid.carga, "No pátio: …").</summary>
        public static bool CartInTheYard(GameState s) => s.Glass?.Cargo != null && s.Glass.Cargo.Count > 0;

        /// <summary>A legenda da manhã (HTML: NV.manhaLegenda; o dia livre da batida 2 com carta é a carta de Bath).</summary>
        public static MorningCaption Morning(GameState s, IGameContent c)
        {
            var beat = s.Beat ?? 0;
            if (s.Mail.Count > 0 && beat == 2 && beat < c.Agenda.Count && c.Agenda[beat].Type == BeatType.Free)
                return MorningCaption.FreeDayBathLetter;
            return s.Mail.Count > 0 ? MorningCaption.NewMorningWithMail : MorningCaption.NewMorning;
        }
    }
}
