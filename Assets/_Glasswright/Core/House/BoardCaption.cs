using Glasswright.Core.Glass;

namespace Glasswright.Core.House
{
    /// <summary>O que a legenda de perto do quadro de encomendas diz (HTML: ge.st quadro, caption).</summary>
    public readonly struct BoardCaption
    {
        public BoardCaption(string pinnedOrder, string guardedOrder, GlassAmounts missing, bool cargoInYard,
            bool glassOrdered, int delivered)
        {
            PinnedOrder = pinnedOrder;
            GuardedOrder = guardedOrder;
            Missing = missing;
            CargoInYard = cargoInYard;
            GlassOrdered = glassOrdered;
            Delivered = delivered;
        }

        /// <summary>A encomenda aceita, presa no quadro (de.accepted); vence as outras linhas. Null se nenhuma.</summary>
        public string PinnedOrder { get; }

        /// <summary>A 1ª carta guardada no quadro (de.vid.guard[0]); null se nenhuma.</summary>
        public string GuardedOrder { get; }

        /// <summary>O vidro que falta para aceitar a carta guardada (NV.vidFalta); vazio quando já dá.</summary>
        public GlassAmounts Missing { get; }

        /// <summary>A charrete está no pátio com vidro (de.vid.carga).</summary>
        public bool CargoInYard { get; }

        /// <summary>Há vidro pedido a caminho (de.vid.pedido).</summary>
        public bool GlassOrdered { get; }

        /// <summary>Quantas encomendas da demo já foram entregues (NV.ordem com de.o "entregue").</summary>
        public int Delivered { get; }
    }
}
