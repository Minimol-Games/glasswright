namespace Glasswright.Core.House
{
    /// <summary>C07 · o que se faz no cômodo do cliente, que muda a luz dele. HTML: H.mode e H.reveal.</summary>
    public enum ClientRoomMode
    {
        /// <summary>A conversa, com a janela quebrada (HTML: "visita").</summary>
        Visit,

        /// <summary>A medição, com a janela quebrada (HTML: "medir").</summary>
        Measure,

        /// <summary>A instalação com o pano na janela (HTML: "instal" com reveal 0).</summary>
        Covered,

        /// <summary>A janela acesa (HTML: "instal" com reveal 1).</summary>
        Revealed,
    }
}
