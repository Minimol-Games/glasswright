namespace Glasswright.Core.Options
{
    /// <summary>
    /// D09 · o jeito de jogar, a base das opções de ofício e de mesa do jogo salvo (HTML: presetBase; E0, na ordem
    /// aconchego, oficina, purista). O Mestre virou a Oficina na mesa de Desafio (<see cref="PresetIds"/>).
    /// </summary>
    public enum PlayStyle
    {
        /// <summary>Aconchego · "Relaxar": a história inteira, sem pressa e com ajuda.</summary>
        Cozy,

        /// <summary>Oficina · "A oficina completa": o padrão; as ferramentas extras vêm da loja.</summary>
        Workshop,

        /// <summary>Purista · "Só montar": só as peças e a mesa, sem cenas.</summary>
        Purist,
    }
}
