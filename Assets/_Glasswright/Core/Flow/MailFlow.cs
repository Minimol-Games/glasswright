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
            var postmanComes = false;

            switch (item.Kind)
            {
                case MailKind.Ada:
                    s.Ftue = 1;
                    AddNote(s, "carta");
                    postmanComes = true;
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
                    break;

                case MailKind.Thanks:
                    s.Wall.Add(new WallItem { IsPhoto = false, OrderId = item.OrderId });
                    break;

                case MailKind.Payment:
                {
                    var ids = item.OrderIds ?? new System.Collections.Generic.List<string> { item.OrderId };
                    var paid = s.Pending.Where(p => ids.Contains(p.OrderId)).ToList();
                    s.Coins += paid.Sum(p => p.Total);
                    foreach (var p in paid.Where(p => !p.Gallery)) s.Receipts[p.OrderId] = p.Total;
                    s.Pending.RemoveAll(p => paid.Contains(p));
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

            // O carteiro (Sr. Pell) bate à porta depois da carta da Ada e traz a 1ª encomenda. HTML: NV.carteiro (L15469).
            if (postmanComes && c.OrderSequence.Count > 0) OrderFlow.Arrive(s, c, c.OrderSequence[0]);
            return item;
        }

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
