using Glasswright.Core.Glass;

namespace Glasswright.Core.House
{
    /// <summary>O que a legenda de perto da charrete do Sr. Tobin diz (HTML: ge.st carroca, caption).</summary>
    public readonly struct CartCaption
    {
        public CartCaption(GlassAmounts cargo, bool crateOnCart, bool glassOrdered)
        {
            Cargo = cargo;
            CrateOnCart = crateOnCart;
            GlassOrdered = glassOrdered;
        }

        /// <summary>O vidro na caçamba, esperando a descarga (de.vid.carga); null se nada. Vence as outras linhas.</summary>
        public GlassAmounts Cargo { get; }

        /// <summary>O caixote está na carroça, pronto para sair pelo portão.</summary>
        public bool CrateOnCart { get; }

        /// <summary>Há vidro pago que chega amanhã (de.vid.pedido): soma a linha patio.semCarga.</summary>
        public bool GlassOrdered { get; }
    }
}
