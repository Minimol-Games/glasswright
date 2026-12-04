using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · uma faixa livre da mesa onde o espalhar põe colunas de peças (HTML: zona { x, y, w, h, lado }). As colunas
    /// crescem para fora do tabuleiro: da direita para a esquerda nas zonas de lado −1, da esquerda para a direita nas
    /// de lado 1.
    /// </summary>
    public readonly struct ScatterZone
    {
        public ScatterZone(double4 rect, int side)
        {
            Rect = rect;
            Side = side;
        }

        /// <summary>x, y, largura, altura.</summary>
        public double4 Rect { get; }

        /// <summary>−1 ou 1 (HTML: lado).</summary>
        public int Side { get; }

        public override string ToString() => $"({Rect.x}, {Rect.y}, {Rect.z}, {Rect.w}) lado {Side}";
    }
}
