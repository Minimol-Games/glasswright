using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · uma peça solta na mesa: o índice no corte, o centro em px da mesa, o ângulo em radianos e se está virada
    /// (HTML: peca.x, peca.y, peca.ang, peca.verso).
    /// </summary>
    public readonly struct LoosePiece
    {
        public LoosePiece(int index, double2 position, double angle, bool back)
        {
            Index = index;
            Position = position;
            Angle = angle;
            Back = back;
        }

        public int Index { get; }

        public double2 Position { get; }

        public double Angle { get; }

        public bool Back { get; }
    }
}
