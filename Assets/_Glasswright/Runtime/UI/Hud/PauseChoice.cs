namespace Glasswright.UI.Hud
{
    /// <summary>E11 · o botão escolhido na pausa da casa (HTML: #gwPause [data-p]).</summary>
    public enum PauseChoice
    {
        /// <summary>"Continuar" ou Esc (data-p="cont").</summary>
        Continue,

        /// <summary>"Caderno" (data-p="cad").</summary>
        Notebook,

        /// <summary>"Opções" (data-p="opc").</summary>
        Options,

        /// <summary>"Algo travou? Arrumar a oficina" (data-p="arrumar").</summary>
        Tidy,

        /// <summary>"Levantar da mesa", só na bancada (data-p="levantar").</summary>
        LeaveTable,

        /// <summary>"Recomeçar vitral" confirmado, só na bancada (data-p="rec-sim").</summary>
        Restart,
    }
}
