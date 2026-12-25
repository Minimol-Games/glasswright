namespace Glasswright.Core.State
{
    /// <summary>Uma carta avulsa já lida, guardada no caderno (HTML: item de de.cadCar).</summary>
    public sealed class KeptLetter
    {
        /// <summary>Id da carta (hale, pembroke, lucy…).</summary>
        public string LetterId { get; set; }

        /// <summary>O dia em que foi lida.</summary>
        public int Day { get; set; }
    }
}
