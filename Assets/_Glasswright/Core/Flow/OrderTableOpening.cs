using Glasswright.Core.Bench.Table;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// D01 · a mesa de uma encomenda: o que o gr({enc}) do HTML passa ao new C7 (v, corte, tamanho, escala e as
    /// opções da abertura).
    /// </summary>
    public sealed class OrderTableOpening
    {
        public OrderTableOpening(string stainedGlass, string cut, int? size, bool shortScale, TableSetup setup)
        {
            StainedGlass = stainedGlass;
            Cut = cut;
            Size = size;
            ShortScale = shortScale;
            Setup = setup;
        }

        /// <summary>Vitral da encomenda, em maiúsculas (HTML: r3(eid).id).</summary>
        public string StainedGlass { get; }

        /// <summary>Corte, pelo id do HTML (classico, radial, chumbo, estrutura).</summary>
        public string Cut { get; }

        /// <summary>Tamanho da mesa; null no corte sem tabela, como o chumbo (HTML: t5).</summary>
        public int? Size { get; }

        /// <summary>Escala curta (peças grandes) ou real.</summary>
        public bool ShortScale { get; }

        /// <summary>Sementes, restauro parcial e sujas; as outras opções com os padrões.</summary>
        public TableSetup Setup { get; }
    }
}
