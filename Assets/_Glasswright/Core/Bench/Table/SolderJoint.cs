using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D06 · uma junta da rede de chumbo na solda: as chaves o ferro fecha uma a uma, o resto fecha em cascata depois
    /// (HTML: os objetos { x, y, g, chave } do _gwInit).
    /// </summary>
    public sealed class SolderJoint
    {
        public SolderJoint(double2 position, int regions)
        {
            Position = position;
            Regions = regions;
        }

        /// <summary>Onde fica, em px da mesa (HTML: ox + x·s, oy + y·s).</summary>
        public double2 Position { get; }

        /// <summary>Quantas regiões do vitral se encontram aqui (HTML: g, regs.size).</summary>
        public int Regions { get; }

        /// <summary>É uma das juntas que o jogador solda com o ferro (HTML: chave).</summary>
        public bool IsKey { get; internal set; }
    }
}
