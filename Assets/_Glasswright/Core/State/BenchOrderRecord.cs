using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;

namespace Glasswright.Core.State
{
    /// <summary>Registro de uma encomenda na bancada (HTML: f.s.encomendas[eid]); só o que as regras da casa usam.</summary>
    public sealed class BenchOrderRecord
    {
        /// <summary>Tamanho nominal em peças (null quando o corte não tem tabela, como o chumbo).</summary>
        public int? Size { get; set; }

        /// <summary>Escala curta (peças grandes) ou real.</summary>
        public bool ShortScale { get; set; }

        /// <summary>Peças da mesa montada (null até a bancada contar).</summary>
        public int? Pieces { get; set; }

        /// <summary>
        /// Semente da encomenda, sorteada ao aceitar e mantida depois: sorteia o restauro parcial e as sujas (HTML:
        /// f.s.encomendas[eid].semente).
        /// </summary>
        public uint? Seed { get; set; }

        /// <summary>
        /// Semente da mesa (giros, viradas e espalhar): a da encomenda misturada ao aceitar, sorteada de novo ao
        /// reiniciar a mesa (HTML: sementeMesa).
        /// </summary>
        public uint? TableSeed { get; set; }

        /// <summary>
        /// D02 · a folha escolhida para cada cor na mesa de corte (0 catedral, 1 opalescente, 2 martelado); vazio antes
        /// (HTML: f.s.encomendas[eid].folhas).
        /// </summary>
        public Dictionary<ColorFamily, int> Sheets { get; } = new Dictionary<ColorFamily, int>();

        /// <summary>D02 · os moldes já foram cortados: a mesa de corte não abre de novo (HTML: cortado).</summary>
        public bool CutDone { get; set; }

        /// <summary>D04 · a mesa guardada no meio; null antes de abrir, ao recomeçar e com o vitral montado (HTML: mesa).</summary>
        public BenchTableSave Table { get; set; }
    }
}
