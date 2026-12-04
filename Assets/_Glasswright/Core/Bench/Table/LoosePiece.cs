using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · uma peça solta na mesa: o índice no corte, o centro em px da mesa, o ângulo em radianos e se está virada
    /// (HTML: peca.x, peca.y, peca.ang, peca.verso). Uma tira de chumbo do corte de estrutura tem o índice do painel
    /// (HTML: tipo "chumbo").
    /// </summary>
    public readonly struct LoosePiece
    {
        public LoosePiece(int index, double2 position, double angle, bool back, bool lead = false)
        {
            IsLead = lead;
            Index = index;
            Position = position;
            Angle = angle;
            Back = back;
        }

        public int Index { get; }

        public double2 Position { get; }

        public double Angle { get; }

        public bool Back { get; }

        /// <summary>É uma tira de chumbo: <see cref="Index"/> é o painel do corte, não a peça de vidro.</summary>
        public bool IsLead { get; }
    }
}
