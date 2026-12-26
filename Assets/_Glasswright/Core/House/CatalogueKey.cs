namespace Glasswright.Core.House
{
    /// <summary>Os comandos do catálogo de discos; o que cada um faz depende de onde está o foco (HTML: SCR.discos key).</summary>
    public enum CatalogueKey
    {
        Left,
        Right,
        Up,
        Down,

        /// <summary>Enter: anota ou risca do cupom, põe o disco do gabinete para tocar ou guarda o canhoto.</summary>
        Confirm,

        /// <summary>Espaço: põe o disco do gabinete para tocar ou guarda o canhoto.</summary>
        Play,

        /// <summary>Tab: entre o catálogo e o gabinete.</summary>
        SwitchZone,

        /// <summary>P: envia o cupom.</summary>
        Post,

        /// <summary>Esc.</summary>
        Back,
    }
}
