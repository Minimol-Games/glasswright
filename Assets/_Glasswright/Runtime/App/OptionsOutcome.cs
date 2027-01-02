namespace Glasswright.App
{
    /// <summary>E11 · o que as Opções mudaram enquanto estavam abertas.</summary>
    internal readonly struct OptionsOutcome
    {
        internal OptionsOutcome(bool changed, bool languageChanged)
        {
            Changed = changed;
            LanguageChanged = languageChanged;
        }

        /// <summary>Alguma opção mudou de valor.</summary>
        internal bool Changed { get; }

        /// <summary>A língua não é mais a de quando a tela abriu.</summary>
        internal bool LanguageChanged { get; }
    }
}
