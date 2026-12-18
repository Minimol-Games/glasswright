using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · onde e como a peça encaixada é desenhada enquanto assenta (HTML: _desenharPeca com settle: d, m, h e g).
    /// </summary>
    public readonly struct SettlePose
    {
        public SettlePose(double2 position, double angle, double scale)
        {
            Position = position;
            Angle = angle;
            Scale = scale;
        }

        /// <summary>O centro da peça, em px da mesa.</summary>
        public double2 Position { get; }

        /// <summary>O giro, indo à volta inteira mais perto.</summary>
        public double Angle { get; }

        /// <summary>A escala do quique (1 − ,02 · sen(π · t)).</summary>
        public double Scale { get; }
    }
}
