namespace Glasswright.Core.State
{
    /// <summary>O grau de precisão de uma cota medida (HTML: GWres, grau; NV.precTxt).</summary>
    public enum MeasureGrade
    {
        /// <summary>"longe": medir de novo.</summary>
        Far,

        /// <summary>"aceita": boa o bastante depois de algumas tentativas.</summary>
        Fair,

        /// <summary>"boa": ±1% (compasso, ±2 cm).</summary>
        Good,

        /// <summary>"justa": ±0,5% (compasso, ±1 cm).</summary>
        Exact,
    }
}
