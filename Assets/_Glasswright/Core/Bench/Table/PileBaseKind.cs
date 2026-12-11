namespace Glasswright.Core.Bench.Table
{
    /// <summary>D08 · de onde vem o nome de um monte (HTML: monte.base.k).</summary>
    public enum PileBaseKind
    {
        /// <summary>"Monte N" (HTML: k "n").</summary>
        Number,

        /// <summary>"Cantos" (HTML: k "canto").</summary>
        Corner,

        /// <summary>"Bordas" (HTML: k "borda").</summary>
        Border,

        /// <summary>"Chumbo" (HTML: k "chumbo").</summary>
        Lead,

        /// <summary>O plural da cor, "Azuis" (HTML: k "cor").</summary>
        Color,
    }
}
