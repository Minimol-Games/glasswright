using System.Collections.Generic;
using Glasswright.Core.Glass;

namespace Glasswright.Core.State
{
    /// <summary>O vidro da casa (HTML: de.vid).</summary>
    public sealed class GlassState
    {
        /// <summary>Na estante, por família (stock).</summary>
        public GlassAmounts Stock { get; set; } = new GlassAmounts();

        /// <summary>Pago na Glass Co., chega na manhã seguinte (pedido); null se nada.</summary>
        public GlassAmounts Ordered { get; set; }

        /// <summary>Na charrete, esperando a descarga no pátio (carga); null se nada.</summary>
        public GlassAmounts Cargo { get; set; }

        /// <summary>Cartas guardadas no quadro por falta de vidro ou mesa ocupada (guard).</summary>
        public List<string> Guarded { get; } = new List<string>();

        /// <summary>Encomenda aceita sem vidro, esperando a compra (semV).</summary>
        public string AcceptedWithoutGlass { get; set; }

        /// <summary>O vidro chegou e o Sr. Tobin ainda não avisou à porta (fala).</summary>
        public bool TobinHasNews { get; set; }

        /// <summary>Quantas vezes o Sr. Tobin já avisou à porta; reveza as falas dele (nt).</summary>
        public int TobinVisits { get; set; }

        /// <summary>Vidro recém-descarregado, ainda não visto na estante (novo).</summary>
        public bool JustArrived { get; set; }

        /// <summary>Última encomenda que teve falta de vidro (teveFalta).</summary>
        public string HadShortage { get; set; }

        /// <summary>
        /// O estoque como estava na última vez que o registro da estante foi aberto; null se nunca (seen.st8).
        /// </summary>
        public GlassAmounts LedgerStock { get; set; }

        /// <summary>Falas e avisos do vidro já mostrados, por chave ("e03": o bilhete da Ada da E03) (seen).</summary>
        public HashSet<string> Seen { get; } = new HashSet<string>();
    }
}
