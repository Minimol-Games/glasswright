namespace Glasswright.Core.House
{
    /// <summary>O que acontece ao soltar o instrumento (HTML: GWrel).</summary>
    public enum MeasureOutcome
    {
        /// <summary>Foi um clique, ou mal saiu do lugar: a dica de segurar e puxar.</summary>
        HoldAndPull,

        /// <summary>Soltou antes da metade: a dica de até onde puxar.</summary>
        PullFurther,

        /// <summary>A medida foi lida.</summary>
        Read,
    }
}
