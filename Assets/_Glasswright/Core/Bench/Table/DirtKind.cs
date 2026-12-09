namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D03 · o tipo de sujeira das peças, que muda a textura dela (HTML: sujeiraTipo, as chaves de N9). Vem do cômodo
    /// do cliente (<see cref="DirtKinds.ForRoom"/>).
    /// </summary>
    public enum DirtKind
    {
        /// <summary>Poeira (HTML: poeira), a de todo cômodo sem tipo próprio.</summary>
        Dust,

        /// <summary>Fuligem (HTML: fuligem): biblioteca e estação.</summary>
        Soot,

        /// <summary>Musgo (HTML: musgo): estufa.</summary>
        Moss,

        /// <summary>Sal (HTML: sal): lanterna.</summary>
        Salt,

        /// <summary>Cera (HTML: cera): capela e nave.</summary>
        Wax,
    }
}
