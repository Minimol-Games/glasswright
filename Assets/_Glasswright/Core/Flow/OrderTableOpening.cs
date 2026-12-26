using Glasswright.Core.Bench.Table;
using Glasswright.Core.Bench.Tools;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// D01 · a mesa de uma encomenda: o que o gr({enc}) do HTML passa ao new C7 (v, corte, tamanho, escala e as
    /// opções da abertura).
    /// </summary>
    public sealed class OrderTableOpening
    {
        public OrderTableOpening(string stainedGlass, string cut, int? size, bool shortScale, TableSetup setup,
            BenchToolOptions tools = null, BenchTableOptions options = null)
        {
            StainedGlass = stainedGlass;
            Cut = cut;
            Size = size;
            ShortScale = shortScale;
            Setup = setup;
            Tools = tools ?? new BenchToolOptions(ToolAccess.Bought, ToolAccess.Bought, ToolAccess.Bought, false);
            Options = options ?? new BenchTableOptions();
        }

        /// <summary>Vitral da encomenda, em maiúsculas (HTML: r3(eid).id).</summary>
        public string StainedGlass { get; }

        /// <summary>Corte, pelo id do HTML (classico, radial, chumbo, estrutura).</summary>
        public string Cut { get; }

        /// <summary>Tamanho da mesa; null no corte sem tabela, como o chumbo (HTML: t5).</summary>
        public int? Size { get; }

        /// <summary>Escala curta (peças grandes) ou real.</summary>
        public bool ShortScale { get; }

        /// <summary>Sementes, restauro parcial, sujas e as opções da mesa do jogo (D09).</summary>
        public TableSetup Setup { get; }

        /// <summary>D09 · as ferramentas da loja na mesa e o "Arrumar a mesa", pelas opções do jogo.</summary>
        public BenchToolOptions Tools { get; }

        /// <summary>D09 · o que a casa faz, os gestos e o que a mesa mostra, pelas opções do jogo.</summary>
        public BenchTableOptions Options { get; }
    }
}
