using System;
using System.Collections.Generic;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Bench.Tools;
using Glasswright.Core.Content;
using Glasswright.Core.Options;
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
        /// o restauro parcial e as sujas do M2, zeradas quando a casa faz a limpeza, e as opções do jogo que o new C7 lê
        /// (giros, viradas, blocos, encaixe, separação à mão e referência; D09), com as ferramentas da loja. HTML: gr({enc}).
        /// </summary>
        /// <param name="random">Só se a encomenda ainda não tiver semente (o aceitar já sorteia).</param>
        /// <param name="keptDirt">
        /// Ao recomeçar o vitral, a sujeira da mesa anterior (<see cref="BenchTable.CurrentDirt"/>), para o que foi
        /// limpo continuar limpo (HTML: za, L.ir("T06", { enc, sujeiraMantida })).
        /// </param>
        public static OrderTableOpening Open(GameState s, IGameContent c, string orderId, Func<double> random = null,
            IReadOnlyDictionary<int, string> keptDirt = null)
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
                KeptDirt = keptDirt,
                Saved = record.Table,
                // D09 · HTML: new C7 lê as opções da mesa e do ofício.
                Rotation = OptionsFlow.Value(s, c, "mesa.rotacao") == "ligada",
                Flips = OptionsFlow.Value(s, c, "mesa.viradas") == "ligada",
                Clusters = OptionsFlow.Value(s, c, "mesa.blocos") == "ligados",
                Snap = Snap(OptionsFlow.Value(s, c, "mesa.encaixe")),
                ManualSeparation = OptionsFlow.Value(s, c, "oficio.separacao") == "manual",
                Reference = Reference(OptionsFlow.Value(s, c, "mesa.referencia")),
            };
            var index = Math.Max(0, IndexOf(c.OrderSequence, orderId));
            var solo = OptionsFlow.IsPurist(s);
            var queue = ToolIntroSetup.QueueOn(solo);
            var tools = new BenchToolOptions(
                BenchToolOptions.Access(OptionsFlow.Value(s, c, "mesa.localizador")),
                BenchToolOptions.Access(OptionsFlow.Value(s, c, "mesa.lupa")),
                BenchToolOptions.Access(OptionsFlow.Value(s, c, "mesa.bandejas")),
                s.PlayStyle == PlayStyle.Cozy)
            {
                Level = Math.Max(index, s.ToolLevel),
                Intro = queue,
                Tutorial = ToolIntroSetup.TutorialOn(false, index, queue, solo, s.ToolTutorialDone,
                    OptionsFlow.Value(s, c, "oficio.orientacao") == "nenhuma"),
                SoloAssembly = solo,
                GuideHand = OptionsFlow.Value(s, c, "mesa.mao_guia") == "ligada",
                Challenge = BenchRecords.IsChallengeTable(s, c),
                CountsRecords = BenchRecords.CountsRecords(s),
                FirstOrder = index == 0,
            };
            return new OrderTableOpening(c.OrderStainedGlass(orderId), c.Cut(orderId), record.Size, record.ShortScale,
                setup, tools, BenchTableOptions.From(s, c));
        }

        /// <summary>
        /// Reiniciar a mesa: a sementeMesa é sorteada de novo e a semente da encomenda fica (HTML: F.sementeMesa = e5()).
        /// A sujeira da mesa anterior vai ao <see cref="Open"/> seguinte (HTML: sujeiraMantida).
        /// </summary>
        public static void Restart(GameState s, string orderId, Func<double> random = null)
        {
            var record = s.BenchOrders[orderId];
            record.TableSeed = Seed(random ?? DefaultRandom());
            record.Table = null; // HTML: za, F.mesa = null
        }

        /// <summary>
        /// Guarda a mesa ao levantar, se o vitral ainda está por montar (HTML: sair → b1, só com a encomenda aceita, na
        /// bancada ou montada sem solda).
        /// </summary>
        public static bool Keep(GameState s, string orderId, BenchTableSave table)
        {
            if (table == null || orderId == null || s.Panels != PanelsLocation.None) return false;
            if (!s.BenchOrders.TryGetValue(orderId, out var record)) return false;
            record.Table = table;
            return true;
        }

        // HTML: V1.indexOf(o); o V1 começa pelas encomendas da demo, na mesma ordem do NV.ordem.
        private static int IndexOf(IReadOnlyList<string> orders, string id)
        {
            for (var i = 0; i < orders.Count; i++)
                if (orders[i] == id) return i;
            return -1;
        }

        // HTML: distEncaixe, Rc[mesa.encaixe] || 22 (tolerante 36, normal 22, exato 10).
        private static SnapTolerance Snap(string value) => value switch
        {
            "tolerante" => SnapTolerance.Tolerant,
            "exato" => SnapTolerance.Exact,
            _ => SnapTolerance.Normal,
        };

        // HTML: mesa.referencia → refModo ("desligada" → null).
        private static ReferenceMode Reference(string value) => value switch
        {
            "mesa" => ReferenceMode.Table,
            "desligada" => ReferenceMode.Off,
            _ => ReferenceMode.Window,
        };

        private static Func<double> DefaultRandom() => new Random().NextDouble;
    }
}
