namespace Glasswright.Core.State
{
    /// <summary>
    /// Etapas da casa que a opção de Ofício "A casa faz" pode tocar sozinha (B16). HTML: NV.OFKEY (L1987),
    /// opções oficio.* da aba Ofício.
    /// </summary>
    public enum CraftStage
    {
        /// <summary>Conversa na visita (vis / visita).</summary>
        Visit,

        /// <summary>Medição da janela (med / medicao).</summary>
        Measure,

        /// <summary>Instalação (inst / instalacao).</summary>
        Install,

        /// <summary>Conferência contra a luz no cavalete (cav / cavalete).</summary>
        Easel,

        /// <summary>Caixote (cx / caixote): sempre da casa desde a v10.</summary>
        Crate,

        /// <summary>Massa em volta do vidro (massa).</summary>
        Putty,

        /// <summary>Pano que cobre a janela (pano): sempre cai sozinho desde a v10.1.</summary>
        Cloth,

        /// <summary>Mesa de corte da bancada (corte).</summary>
        Cut,

        /// <summary>Descarga do vidro da charrete (desc / descarga).</summary>
        Unload,

        /// <summary>Limpeza das peças sujas na bancada (oficio.limpeza "pular": as peças já vêm limpas à mesa).</summary>
        Cleaning,
    }
}
