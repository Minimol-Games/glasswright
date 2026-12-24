namespace Glasswright.Core.House
{
    /// <summary>As etapas da instalação do vitral no vão (HTML: ln("instal"), n.step; np = NV.np()).</summary>
    public enum InstallStep
    {
        /// <summary>Os painéis sobem ao vão, de baixo para cima (step 0 a np − 1).</summary>
        Panels,

        /// <summary>A faca corre a massa em volta do caixilho (step np).</summary>
        Putty,

        /// <summary>Falta o pano cair (step np + 1).</summary>
        Cloth,

        /// <summary>A janela acesa, sem HUD, até o cartão de entrega (step 98).</summary>
        Revealed,

        /// <summary>Acabou: voltar para casa, ou às memórias (step 99).</summary>
        Done,
    }
}
