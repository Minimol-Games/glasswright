using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// C11/B05 · ler o correio da manhã, um item por vez, na ordem da fila. Cada tipo tem o seu efeito; depois o item sai
    /// (done1). HTML: tela "correio" (app.js L10476–10490), o barbante do pagamento (L10538–10600) e NV.cartaLida.
    /// As animações, legendas e sons ficam com a apresentação.
    /// </summary>
    public static class MailFlow
    {
        /// <summary>Lê o primeiro item do correio. Devolve o item lido, ou null se o correio estiver vazio.</summary>
        public static MailItem ReadNext(GameState s, IGameContent c)
        {
            if (s.Mail.Count == 0) return null;
            var item = s.Mail[0];

            switch (item.Kind)
            {
                case MailKind.Ada:
                    s.Ftue = 1;
                    AddNote(s, "carta");
                    break;

                case MailKind.Order:
                    // Com outra encomenda em produção, a carta espera no quadro; senão é aceita.
                    if (OrderFlow.HasActiveOrder(s) && s.CurrentOrder != item.OrderId)
                    {
                        GlassFlow.Init(s, c);
                        GlassFlow.Guard(s, item.OrderId);
                    }
                    else OrderFlow.Accept(s, c, item.OrderId);
                    break;

                case MailKind.Letter:
                    ReadLetter(s, item.LetterId);
                    if (!s.KeptLetters.Exists(k => k.LetterId == item.LetterId))
                        s.KeptLetters.Add(new KeptLetter { LetterId = item.LetterId, Day = s.Day });
                    break;

                case MailKind.Thanks:
                    s.Wall.Add(new WallItem { IsPhoto = false, OrderId = item.OrderId });
                    break;

                case MailKind.Payment:
                {
                    var ids = item.OrderIds ?? new System.Collections.Generic.List<string> { item.OrderId };
                    var paid = s.Pending.Where(p => ids.Contains(p.OrderId)).ToList();
                    var total = paid.Sum(p => p.Total);
                    s.Coins += total;
                    foreach (var p in paid.Where(p => !p.Gallery))
                    {
                        s.Receipts[p.OrderId] = p.Total;
                        if (p.Parts.HasValue) s.ReceiptParts[p.OrderId] = p.Parts.Value;
                    }
                    s.Pending.RemoveAll(p => paid.Contains(p));
                    // B15: recibo novo nomeia as encomendas; sem recibo, o vale da galeria (HTML: CX.olha).
                    var receipts = paid.Where(p => !p.Gallery).Select(p => p.OrderId).ToList();
                    if (receipts.Count > 0) LedgerFlow.Record(s, total, LedgerReason.OrderPayment, receipts);
                    else LedgerFlow.Record(s, total, paid.Any(p => p.Gallery) ? LedgerReason.GalleryVoucher : LedgerReason.Voucher);
                    break;
                }

                case MailKind.Package:
                    if (item.Package != null)
                    {
                        s.PackagesMailed.RemoveAll(t => item.Package.Contains(t));
                        s.NewTools.AddRange(item.Package);
                    }
                    break;

                case MailKind.Record:
                    if (item.RecordIds != null) RecordsFlow.Open(s, item.RecordIds);
                    break;

                case MailKind.Postcard:
                    AddNote(s, "postal");
                    break;
            }

            // done1: o item sai da fila.
            s.Mail.Remove(item);
            s.MailDone = s.Mail.Count == 0;
            return item;
        }

        /// <summary>Lida a carta da Ada, o Sr. Pell ainda não se apresentou (HTML: de.ftue === 1 na loja).</summary>
        public static bool FirstPostmanDue(GameState s) => s.Ftue == 1;

        /// <summary>
        /// O Sr. Pell bate à porta pela primeira vez, na volta à loja depois da carta da Ada, e traz a 1ª encomenda.
        /// Devolve false se não é a vez dele. HTML: NV.carteiro (L23817).
        /// </summary>
        public static bool FirstPostman(GameState s, IGameContent c)
        {
            if (!FirstPostmanDue(s)) return false;
            s.Ftue = 2;
            if (c.OrderSequence.Count > 0) OrderFlow.Arrive(s, c, c.OrderSequence[0]);
            return true;
        }

        /// <summary>
        /// A mesa do correio ficou vazia: o correio do dia foi lido. HTML: correio n.finish (de.mailDone = !0).
        /// </summary>
        public static void Finish(GameState s) => s.MailDone = true;

        /// <summary>Efeitos das cartas avulsas. HTML: NV.cartaLida.</summary>
        private static void ReadLetter(GameState s, string letterId)
        {
            switch (letterId)
            {
                case "hale":
                    s.HaleCardRead = true;
                    break;
                case "pembroke":
                    s.GalleryUnlocked = true;
                    break;
            }
        }

        private static void AddNote(GameState s, string noteId)
        {
            if (!s.Notes.Contains(noteId)) s.Notes.Add(noteId);
        }
    }
}
