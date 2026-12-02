namespace Glasswright.Core.Flow
{
    /// <summary>
    /// O que fazer agora (HTML: NV.proximoPasso().curto). O texto de cada um fica com a localização; o Core só decide qual.
    /// </summary>
    public enum NextStepKind
    {
        // ---------- encomenda em produção ----------

        /// <summary>"medir a janela (porta da rua, mapa)"</summary>
        MeasureWindow,

        /// <summary>"montar o vitral na mesa (oficina)"</summary>
        BuildOnTable,

        /// <summary>"levar o painel ao pátio (oficina)"</summary>
        CarryPanelsToYard,

        /// <summary>"despachar antes o caixote da galeria (pátio)"</summary>
        ShipGalleryCrateFirst,

        /// <summary>"embalar e despachar o caixote (pátio)" — encomenda por carta</summary>
        PackAndShip,

        /// <summary>"embalar e carregar o caixote (pátio)" — encomenda presencial</summary>
        PackAndLoad,

        /// <summary>"despachar com o Sr. Tobin (pátio)"</summary>
        DispatchWithTobin,

        /// <summary>"instalar a janela (mapa)"</summary>
        InstallWindow,

        /// <summary>"seguir a encomenda no quadro (loja)"</summary>
        FollowOrder,

        // ---------- encomenda aceita sem vidro (embrulho L24373) ----------

        /// <summary>"medir a janela (mapa); o vidro chega amanhã"</summary>
        MeasureGlassArrivesTomorrow,

        /// <summary>"virar a folha: a charrete traz o vidro"</summary>
        TurnPageCartBringsGlass,

        /// <summary>"medir a janela e comprar o vidro (mapa)"</summary>
        MeasureAndBuyGlass,

        // ---------- correio e carta guardada ----------

        /// <summary>"abrir a carta na correspondência (mesa da loja)"</summary>
        OpenOrderLetter,

        /// <summary>"ler a correspondência (mesa da loja)"</summary>
        ReadMail,

        /// <summary>"aceitar a carta guardada (quadro, loja)"</summary>
        AcceptGuardedLetter,

        /// <summary>"descarregar a charrete (pátio)"</summary>
        UnloadCart,

        /// <summary>"fechar o dia: a charrete traz o vidro"</summary>
        CloseDayCartBringsGlass,

        /// <summary>"comprar o vidro que falta (mapa, Glass Co.)"</summary>
        BuyMissingGlass,

        /// <summary>"ganhar xelins na pasta da galeria (oficina)"</summary>
        EarnInGallery,

        // ---------- galeria ----------

        /// <summary>"montar o desenho da galeria (mesa)"</summary>
        BuildGalleryBoard,

        /// <summary>"levar o vitral da galeria ao caixote (pátio)"</summary>
        CarryGalleryToCrate,

        /// <summary>"despachar o caixote para Bath (charrete)"</summary>
        ShipGalleryToBath,

        // ---------- nada pendente ----------

        /// <summary>"virar a folha no calendário (loja)"</summary>
        TurnPage,
    }
}
