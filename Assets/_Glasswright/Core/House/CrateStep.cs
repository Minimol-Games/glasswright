namespace Glasswright.Core.House
{
    /// <summary>Onde está a expedição (HTML: ln("expedicao") n.step).</summary>
    public enum CrateStep
    {
        /// <summary>Painéis no cavalete do pátio; a casa vai embalar (step 0).</summary>
        Packing,

        /// <summary>Caixote fechado e carimbado, à espera da carroça (step 6).</summary>
        Packed,

        /// <summary>Caixote na carroça (step 7).</summary>
        Loaded,

        /// <summary>Encomenda por carta: o Sr. Tobin levou o caixote e a encomenda foi entregue (de.panels = "enviado").</summary>
        Dispatched,
    }
}
