using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>B01/B02 · virar o dia: agenda, correio da manhã, pagamentos e o reinício da produção.</summary>
    public static class DayFlow
    {
        /// <summary>Índices das batidas por número de entregas, para save sem batida. HTML: NV.beatMigra.</summary>
        private static readonly int[] BeatByDeliveries = { 0, 1, 3, 4, 6, 8 };

        /// <summary>Save sem batida: deduz pelo número de entregas. HTML: NV.beatMigra.</summary>
        public static void MigrateBeat(GameState s, IGameContent c)
        {
            if (s.Beat.HasValue) return;
            var delivered = c.OrderSequence.Count(e => s.Orders[e] == OrderStage.Delivered);
            s.Beat = delivered >= 6 ? 9 : BeatByDeliveries[delivered];
        }

        /// <summary>
        /// Decide a batida seguinte: a história entregue ou o dia livre avançam; a história não entregue vira dia extra.
        /// HTML: NV.agendaVira.
        /// </summary>
        public static AgendaTurn TurnAgenda(GameState s, IGameContent c)
        {
            MigrateBeat(s, c);
            var beat = s.Beat.GetValueOrDefault();
            var b = beat < c.Agenda.Count ? c.Agenda[beat] : c.Agenda[c.Agenda.Count - 1];
            if ((b.Type == BeatType.Story && s.Orders[b.OrderId] == OrderStage.Delivered) || b.Type == BeatType.Free)
            {
                s.Beat = beat + 1;
                return new AgendaTurn(b.Skip, false, beat, beat + 1);
            }
            return new AgendaTurn(1, b.Type == BeatType.Story, beat, beat);
        }

        /// <summary>
        /// O que a batida nova traz: a carta da história (e o cartão do Sr. Hale na manhã do B1) ou as cartas avulsas
        /// dos dias livres (B2 Pembroke e Lucy, que libera a galeria; B5 Ada; B7 Bath e o 2º postal da Ada).
        /// HTML: NV.beatEntra.
        /// </summary>
        public static void EnterBeat(GameState s, IGameContent c, int index)
        {
            if (index < 0 || index >= c.Agenda.Count) return;
            var b = c.Agenda[index];
            if (b.Type == BeatType.Story)
            {
                OrderFlow.Arrive(s, c, b.OrderId);
                if (index == 1 && !s.HaleCardSent)
                {
                    s.HaleCardSent = true;
                    s.Mail.Add(MailItem.LetterFrom("hale"));
                    s.MailDone = false;
                }
                return;
            }
            if (b.Type == BeatType.End) return;
            if (index == 2)
            {
                if (!GlassSafety.HasPembrokeLetter(s)) s.Mail.Add(MailItem.LetterFrom("pembroke"));
                s.Mail.Add(MailItem.LetterFrom("lucy"));
                s.GalleryUnlocked = true;
            }
            else if (index == 5) s.Mail.Add(MailItem.LetterFrom("ada2"));
            else if (index == 7)
            {
                s.Mail.Add(MailItem.LetterFrom("bath"));
                s.Mail.Add(MailItem.LetterFrom("adaPostal2"));
            }
            s.MailDone = false;
        }

        /// <summary>
        /// Um dia novo. Semântica final dos embrulhos do HTML (L24359 → L23136): o vidro pago sobe na charrete;
        /// a agenda vira e o dia avança; pagamentos viram cartas (galeria: uma por vale); agradecimentos que já
        /// esperaram uma manhã saem; o postal da Ada depois da E01; a batida nova traz o seu correio; a produção só
        /// zera se a encomenda já foi entregue (Fechado não desfaz).
        /// </summary>
        public static void NewDay(GameState s, IGameContent c)
        {
            GlassFlow.ArriveOrdered(s);
            var turn = TurnAgenda(s, c);
            s.Day += turn.Skip;
            RecordsFlow.Arrive(s); // NV.diaAvanca → discoChega: o disco pedido chega na data

            var fresh = s.Pending.Where(p => !p.Mailed).ToList();
            foreach (var p in fresh) p.Mailed = true;
            var orderPays = fresh.Where(p => !p.Gallery && !p.RecordsOnly).ToList();
            if (orderPays.Count > 0)
                s.Mail.Add(new MailItem
                {
                    Kind = MailKind.Payment,
                    OrderId = orderPays[orderPays.Count - 1].OrderId,
                    OrderIds = orderPays.Select(p => p.OrderId).ToList(),
                });
            foreach (var p in fresh.Where(p => p.Gallery))
                s.Mail.Add(new MailItem { Kind = MailKind.Payment, Gallery = true, OrderId = p.OrderId, OrderIds = new List<string> { p.OrderId } });

            // Ferramentas pagas na Glass Co.: um pacote só no correio (junta com o que já houver).
            if (s.Package.Count > 0)
            {
                var parcel = s.Mail.Find(m => m.Kind == MailKind.Package);
                if (parcel == null)
                    s.Mail.Add(new MailItem { Kind = MailKind.Package, OrderIds = new List<string>(), Package = new List<string>(s.Package) });
                else
                    (parcel.Package ??= new List<string>()).AddRange(s.Package);
                s.PackagesMailed.AddRange(s.Package);
                s.Package.Clear();
            }

            // Entregas com a economia desligada (recordes) não viram carta.
            s.Pending.RemoveAll(p => p.RecordsOnly);

            foreach (var t in s.ThanksQueue)
                if (!t.Wait && !t.Mailed)
                {
                    s.Mail.Add(new MailItem { Kind = MailKind.Thanks, OrderId = t.OrderId });
                    t.Mailed = true;
                }
            foreach (var t in s.ThanksQueue) t.Wait = false;

            if (s.Orders["E01"] == OrderStage.Delivered && !s.AdaPostcardSent)
            {
                s.Mail.Add(new MailItem { Kind = MailKind.Postcard });
                s.AdaPostcardSent = true;
            }

            if (!turn.ExtraDay && turn.To != turn.From) EnterBeat(s, c, turn.To);
            s.MailDone = s.Mail.Count == 0;

            if (string.IsNullOrEmpty(s.CurrentOrder) || s.Orders[s.CurrentOrder] == OrderStage.Delivered)
            {
                s.CurrentOrder = null;
                s.Accepted = s.Measured = s.Built = s.Lit = s.Shipped = s.Installed = false;
                s.MeasuredDay = null;
                s.MeasureGrades.Clear();
                s.Panels = PanelsLocation.None;
            }
            s.Hour = 0;
        }

        /// <summary>Virar a folha do calendário (por entrega, placa Fechado ou dia livre). HTML: NV.virarDia, sem a apresentação.</summary>
        public static void TurnDay(GameState s, IGameContent c) => NewDay(s, c);
    }
}
