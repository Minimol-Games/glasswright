namespace Glasswright.Core.Options
{
    /// <summary>E11 · o subtítulo que junta opções numa aba (HTML: .t10-grupo).</summary>
    public enum OptionGroup
    {
        None,

        /// <summary>"Etapas do ofício": o que a casa pode fazer sozinha (HTML: GWETAPAS).</summary>
        CraftSteps,

        /// <summary>"Outros ajustes do ofício".</summary>
        CraftOthers,

        /// <summary>"Como a mesa se comporta".</summary>
        TableBehavior,

        /// <summary>"Ajudas e vitrais".</summary>
        TableAids,
    }
}
