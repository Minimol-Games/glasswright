namespace Glasswright.Core.Notebook
{
    /// <summary>Uma linha de "Depois" na página Hoje (HTML: SCR.cad depois).</summary>
    public enum LaterKind
    {
        /// <summary>"Ler a correspondência", na mesa da loja.</summary>
        ReadMail,

        /// <summary>"Montar o vitral da galeria na mesa".</summary>
        BuildGallery,

        /// <summary>"Levar o vitral da galeria ao caixote".</summary>
        CrateGallery,

        /// <summary>"Despachar para Bath".</summary>
        ShipGallery,

        /// <summary>"Aceitar a carta guardada no quadro".</summary>
        AcceptGuarded,

        /// <summary>"Descarregar a charrete no pátio".</summary>
        UnloadCart,

        /// <summary>"Pedir o vidro que falta", daqui mesmo.</summary>
        OrderGlassHere,

        /// <summary>"Comprar o vidro que falta", na Glass Co.</summary>
        BuyGlass,

        /// <summary>"Fazer um vitral para a galeria de Bath".</summary>
        GalleryFolder,

        /// <summary>"Virar a folha: a charrete traz o vidro".</summary>
        TurnPage,
    }
}
