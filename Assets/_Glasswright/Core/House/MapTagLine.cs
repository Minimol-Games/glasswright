namespace Glasswright.Core.House
{
    /// <summary>
    /// C12 · a segunda linha da etiqueta de um alfinete do mapa (HTML: z_, linha em itálico: Sf[].sub, "fechada por
    /// ora" ou o estado da encomenda k_).
    /// </summary>
    public enum MapTagLine
    {
        /// <summary>"voltar para casa" (HTML: Sf casa .sub).</summary>
        GoHome,

        /// <summary>"vidro e ferramentas" (HTML: Sf forn .sub).</summary>
        GlassAndTools,

        /// <summary>"fechada por ora" (HTML: !NV.fornAberto()).</summary>
        Closed,

        /// <summary>"entregue".</summary>
        Delivered,

        /// <summary>"carta na correspondência": a carta de outro cliente, guardada.</summary>
        LetterInTheMail,

        /// <summary>"instalação": painéis na carroça.</summary>
        Installation,

        /// <summary>"medida · vitral em produção".</summary>
        InProduction,

        /// <summary>"visita e medição".</summary>
        Visit,
    }
}
