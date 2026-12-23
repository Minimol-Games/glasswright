using Glasswright.Core.Glass;

namespace Glasswright.Core.House
{
    /// <summary>A ficha presa com clipe na carta de encomenda (C11). HTML: NV.fichaLetter.</summary>
    public readonly struct OrderCard
    {
        public OrderCard(bool byPost, int payPreview, OrderCardGlass glass, GlassAmounts need, GlassAmounts shortfall)
        {
            ByPost = byPost;
            PayPreview = payPreview;
            Glass = glass;
            Need = need;
            Shortfall = shortfall;
        }

        /// <summary>Encomenda por correio: a 1ª linha é "{cidade} · planta anexa" (59b43090); senão, lugar e forma (703a677c).</summary>
        public bool ByPost { get; }

        /// <summary>"Paga {0} xelins na entrega" (b1d5eb20). HTML: NV.pagaPrev.</summary>
        public int PayPreview { get; }

        public OrderCardGlass Glass { get; }

        /// <summary>O vidro que a encomenda pede, por família na ordem das chaves (NV.vidNeed).</summary>
        public GlassAmounts Need { get; }

        /// <summary>O que falta na estante (NV.vidFalta); vazio fora do modo ligado.</summary>
        public GlassAmounts Shortfall { get; }
    }
}
