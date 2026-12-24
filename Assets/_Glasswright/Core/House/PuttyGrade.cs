namespace Glasswright.Core.House
{
    /// <summary>O selo da massa passada à mão (HTML: n.GWmFim, GWJUICE.seloTela).</summary>
    public enum PuttyGrade
    {
        /// <summary>"vedada".</summary>
        Sealed,

        /// <summary>"bem vedada" (5834f72c): 78% de cordão cheio ou mais.</summary>
        WellSealed,

        /// <summary>"massa de uma passada" (c5090a42): 90% ou mais, com no máximo duas paradas.</summary>
        SinglePass,
    }
}
