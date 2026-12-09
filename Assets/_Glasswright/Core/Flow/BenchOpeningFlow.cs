using System;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// D01 · a mesa abre a partir da encomenda: as sementes sorteadas ao aceitar, o que a abertura passa ao new C7 e o
    /// reiniciar. HTML: bancada f.aceitar (e5, sementeMesa) e gr({enc}) até o new C7, e o reiniciar da mesa
    /// (sementeMesa = e5()).
    /// </summary>
    public static class BenchOpeningFlow
    {
        /// <summary>Um sorteio de semente: Math.random() * 4294967295 &gt;&gt;&gt; 0. HTML: e5.</summary>
        public static uint Seed(Func<double> random) => (uint)(random() * 4294967295.0);

        /// <summary>
        /// Sorteia a semente da encomenda e deriva a sementeMesa, só as que faltam (HTML: f.aceitar,
        /// semente == null &amp;&amp; (semente = e5()), sementeMesa == null &amp;&amp; (sementeMesa = semente ^ 1540483477)).
        /// </summary>
        public static void DrawSeeds(BenchOrderRecord record, Func<double> random)
        {
            record.Seed ??= Seed(random ?? DefaultRandom());
            record.TableSeed ??= TableSetup.TableSeedFor(record.Seed.Value);
        }

        /// <summary>
        /// O que a mesa da encomenda abre: vitral, corte, tamanho, escala e o <see cref="TableSetup"/> com as sementes,
        /// o restauro parcial e as sujas do M2, zeradas quando a casa faz a limpeza. As outras opções da mesa ficam
        /// com os padrões, para quem abre a mesa preencher. HTML: gr({enc}).
        /// </summary>
        /// <param name="random">Só se a encomenda ainda não tiver semente (o aceitar já sorteia).</param>
        public static OrderTableOpening Open(GameState s, IGameContent c, string orderId, Func<double> random = null)
        {
            if (!s.BenchOrders.TryGetValue(orderId, out var record)) s.BenchOrders[orderId] = record = new BenchOrderRecord();
            DrawSeeds(record, random);
            var terms = c.Terms(orderId);
            var setup = new TableSetup
            {
                Seed = record.TableSeed!.Value,
                PieceSeed = record.Seed!.Value,
                PartialPercent = terms.PartialPercent,
                // HTML: f.opcao("oficio.limpeza") === "pular" ? 0 : M2.sujas.
                DirtyCount = CraftFlow.IsAuto(s, CraftStage.Cleaning) ? 0 : terms.DirtySheets,
                // HTML: gr, sujeiraTipo pelo cômodo do cliente (M2.comodo).
                DirtKind = DirtKinds.ForRoom(c.OrderRoom(orderId)),
            };
            return new OrderTableOpening(c.OrderStainedGlass(orderId), c.Cut(orderId), record.Size, record.ShortScale,
                setup);
        }

        /// <summary>
        /// Reiniciar a mesa: a sementeMesa é sorteada de novo e a semente da encomenda fica (HTML: F.sementeMesa = e5()).
        /// </summary>
        public static void Restart(GameState s, string orderId, Func<double> random = null)
        {
            var record = s.BenchOrders[orderId];
            record.TableSeed = Seed(random ?? DefaultRandom());
        }

        private static Func<double> DefaultRandom() => new Random().NextDouble;
    }
}
