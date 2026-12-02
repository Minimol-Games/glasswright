using System.Collections.Generic;

namespace Glasswright.Core.State
{
    /// <summary>Um item do correio da manhã (HTML: item de de.mail, com o tipo em <c>k</c>).</summary>
    public sealed class MailItem
    {
        public MailKind Kind { get; set; }

        /// <summary>Encomenda ligada (eid), se houver.</summary>
        public string OrderId { get; set; }

        /// <summary>Encomendas pagas juntas numa carta de pagamento (eids).</summary>
        public List<string> OrderIds { get; set; }

        /// <summary>Id da carta avulsa (k:"car"): hale, pembroke, lucy, ada2, bath, adaPostal2…</summary>
        public string LetterId { get; set; }

        /// <summary>Vale da galeria (gal: 1).</summary>
        public bool Gallery { get; set; }

        /// <summary>Ferramentas no pacote (pkg).</summary>
        public List<string> Package { get; set; }

        /// <summary>Discos no pacote do catálogo (ids).</summary>
        public List<string> RecordIds { get; set; }

        public static MailItem Order(string orderId) => new MailItem { Kind = MailKind.Order, OrderId = orderId };
        public static MailItem LetterFrom(string letterId) => new MailItem { Kind = MailKind.Letter, LetterId = letterId };
    }
}
