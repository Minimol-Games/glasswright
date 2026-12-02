namespace Glasswright.Core.State
{
    /// <summary>Como o vidro conta no jogo (HTML: NV.vidMode).</summary>
    public enum GlassMode
    {
        /// <summary>"on": o vidro é um recurso (padrão).</summary>
        On,

        /// <summary>"relax": preset Aconchego; o vidro não falta.</summary>
        Relax,

        /// <summary>"off": "só montar"; sem vidro.</summary>
        Off,
    }
}
