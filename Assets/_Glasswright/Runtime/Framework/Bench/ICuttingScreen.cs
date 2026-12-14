using Glasswright.Core.Bench.Cutting;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D02 · a tela da mesa de corte, por cima da bancada (HTML: gw10_mesaCorte, z-index 9000). A bancada abre com a
    /// mesa e o desenho; a tela anda o relógio, recebe o input e some sozinha depois de levar as peças
    /// (<see cref="CuttingTable.Closed"/>). Implementada pela view da UI; a bancada a recebe no Inspector.
    /// </summary>
    public interface ICuttingScreen
    {
        /// <summary>A mesa aberta; null fechada.</summary>
        CuttingTable Table { get; }

        /// <summary>Abre a mesa de corte da encomenda <paramref name="title"/> (HTML: M2[eid].titulo).</summary>
        void Open(CuttingTable table, CuttingArt art, string title);

        /// <summary>Fecha na hora, sem levar (HTML: fechar(true), ao sair da bancada).</summary>
        void Close();
    }
}
