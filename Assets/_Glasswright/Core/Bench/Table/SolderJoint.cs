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

        /// <summary>Segundos desde que a gota assentou; −1 com a junta aberta (HTML: t).</summary>
        public double Age { get; internal set; } = -1;

        /// <summary>A junta está fechada (HTML: t &gt;= 0).</summary>
        public bool Seated => Age >= 0;

        /// <summary>
        /// A nota da gota que assentou: limpa ou boa; null com a junta aberta. A cascata e a solda automática assentam
        /// limpas (HTML: q, "limpo" ou "boa").
        /// </summary>
        public SolderGrade? Grade { get; internal set; }

        /// <summary>Quantas solturas falharam nesta junta: pouca solda ou escorreu (HTML: err).</summary>
        public int Errors { get; internal set; }

        /// <summary>
        /// A sujeira que as falhas deixam: ,5 por pouca solda, 1 por escorrida; aumenta o pó em volta da gota, que a
        /// fase de polir tira (HTML: suj).
        /// </summary>
        public double Dirt { get; internal set; }

        /// <summary>A gota assentou sem nenhum erro antes; null enquanto o ferro não a fechou (HTML: prim).</summary>
        public bool? FirstTry { get; internal set; }
    }
}
