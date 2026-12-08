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
    }
}
