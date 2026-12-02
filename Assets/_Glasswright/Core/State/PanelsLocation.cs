namespace Glasswright.Core.State
{
    /// <summary>Onde estão os painéis da encomenda em produção (HTML: de.panels).</summary>
    public enum PanelsLocation
    {
        /// <summary>"none"</summary>
        None = 0,

        /// <summary>"mesa": montados na mesa.</summary>
        Table,

        /// <summary>"patio": no cavalete do pátio.</summary>
        Yard,

        /// <summary>"caixote": embalados.</summary>
        Crate,

        /// <summary>"carroca": na charrete.</summary>
        Cart,

        /// <summary>"inst": instalados na janela do cliente.</summary>
        Installed,
    }
}
