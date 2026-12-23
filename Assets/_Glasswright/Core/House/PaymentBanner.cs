using System.Collections.Generic;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C11/B05 · o banner do maço de pagamento depois de puxar o barbante: o total, as encomendas pagas (para o nome
    /// das janelas e o bilhete de cada cliente) e se é só o vale da galeria. HTML: correio rt "Puxar o barbante" done
    /// (pds, pd.total, GWjan, GWrec, Oe.banner).
    /// </summary>
    public sealed class PaymentBanner
    {
        public PaymentBanner(int total, IReadOnlyList<string> orderIds, IReadOnlyList<KeyValuePair<string, int>> receipts, bool galleryVoucher)
        {
            Total = total;
            OrderIds = orderIds;
            Receipts = receipts;
            GalleryVoucher = galleryVoucher;
        }

        /// <summary>A soma dos pagamentos do maço (pd.total).</summary>
        public int Total { get; }

        /// <summary>As encomendas pagas, na ordem do de.pend (GWjan: o nome de cada janela).</summary>
        public IReadOnlyList<string> OrderIds { get; }

        /// <summary>As encomendas com bilhete do cliente (NV.RECIBO) e o total de cada uma, fora as vendas da galeria.</summary>
        public IReadOnlyList<KeyValuePair<string, int>> Receipts { get; }

        /// <summary>Todos os pagamentos são da galeria: o título é "Vale postal · Galeria Pembroke" (3b18270b).</summary>
        public bool GalleryVoucher { get; }
    }
}
