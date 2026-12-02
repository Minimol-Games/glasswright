namespace Glasswright.Framework.Reading
{
    /// <summary>Tipo de texto de leitura (GWLE act.tipo).</summary>
    public enum ReadingKind
    {
        /// <summary>Fala num balão; modal por padrão.</summary>
        Dialogue,

        /// <summary>Legenda; não modal: o clique que a fecha segue para a cena.</summary>
        Caption,

        Banner,
    }
}
