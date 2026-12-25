namespace Glasswright.Core.Notebook
{
    /// <summary>Aonde leva o botão do passo de agora (HTML: SCR.cad destino).</summary>
    public enum NotebookPlace
    {
        /// <summary>Sem atalho: o passo fica só descrito.</summary>
        None,

        /// <summary>"Pedir o vidro · {n} xelins", daqui mesmo (com a conta no Sr. Hale).</summary>
        OrderGlassHere,

        /// <summary>"Ir à Glass Co.", pelo mapa.</summary>
        GlassCo,

        /// <summary>"Abrir a pasta de Bath", na oficina.</summary>
        GalleryFolder,

        /// <summary>"Ver o calendário", na loja.</summary>
        Calendar,

        /// <summary>"Ver a correspondência", na mesa da loja.</summary>
        Mail,

        /// <summary>"Ver o quadro de encomendas", na loja.</summary>
        OrderBoard,

        /// <summary>"Abrir o mapa", no lugar da encomenda.</summary>
        Map,

        /// <summary>"Ir à mesa da oficina".</summary>
        Table,

        /// <summary>"Ir ao pátio", no caixote.</summary>
        Crate,

        /// <summary>"Ir ao pátio", na charrete do Sr. Tobin.</summary>
        Cart,
    }
}
