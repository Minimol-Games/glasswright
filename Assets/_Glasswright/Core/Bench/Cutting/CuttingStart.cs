namespace Glasswright.Core.Bench.Cutting
{
    /// <summary>D02 · o que a bancada faz com a mesa de corte ao abrir (HTML: o gancho de Ftq.porQuadro em T06).</summary>
    public enum CuttingStart
    {
        /// <summary>Nada: já cortado, ou as peças já estão sendo montadas.</summary>
        None,

        /// <summary>Abre a mesa de corte.</summary>
        Open,

        /// <summary>A casa corta sozinha (oficio.corte): as peças vão direto aos montes.</summary>
        Piles,
    }
}
