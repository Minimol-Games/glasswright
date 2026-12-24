using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>A leitura de uma cota (HTML: GWres: lido, grau, falt).</summary>
    public readonly struct MeasureResult
    {
        public MeasureResult(MeasureOutcome outcome, double reading = 0, MeasureGrade grade = MeasureGrade.Far, bool isShort = false)
        {
            Outcome = outcome;
            Reading = reading;
            Grade = grade;
            Short = isShort;
        }

        public MeasureOutcome Outcome { get; }

        /// <summary>O valor lido, em cm.</summary>
        public double Reading { get; }

        public MeasureGrade Grade { get; }

        /// <summary>A leitura ficou abaixo da medida certa ("faltou"); senão, "passou".</summary>
        public bool Short { get; }
    }
}
