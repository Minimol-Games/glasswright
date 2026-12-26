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
            var setup = Setup(s, c, record, keptDirt);
            setup.PartialPercent = terms.PartialPercent;
            // HTML: f.opcao("oficio.limpeza") === "pular" ? 0 : M2.sujas.
            setup.DirtyCount = CraftFlow.IsAuto(s, CraftStage.Cleaning) ? 0 : terms.DirtySheets;
            // HTML: gr, sujeiraTipo pelo cômodo do cliente (M2.comodo).
            setup.DirtKind = DirtKinds.ForRoom(c.OrderRoom(orderId));
            return new OrderTableOpening(c.OrderStainedGlass(orderId), c.Cut(orderId), record.Size, record.ShortScale,
                setup, Tools(s, c, Math.Max(0, IndexOf(c.OrderSequence, orderId)), false), BenchTableOptions.From(s, c));
        }

        /// <summary>
        /// D01 · o que a mesa da prancha da galeria abre: sem restauro parcial, sem sujas e sem a mesa de corte. A mesa
        /// guardada volta com a semente dela; sem ela, a semente é sorteada. HTML: gr({ livre: !0 }), ftq_mesaLivrePara.
        /// </summary>
        /// <param name="random">Só se a prancha não tiver mesa guardada.</param>
        /// <param name="keptDirt">Como no <see cref="Open"/>.</param>
        public static OrderTableOpening OpenGallery(GameState s, IGameContent c, Func<double> random = null,
            IReadOnlyDictionary<int, string> keptDirt = null)
        {
            var board = s.ActiveBoard;
            if (!s.GalleryTables.TryGetValue(board.Key, out var record))
                s.GalleryTables[board.Key] = record = new BenchOrderRecord();
            record.Size = board.Size;
            record.ShortScale = board.Scale == "curta";
            record.CutDone = true;
            if (record.Table == null || record.Seed == null)
            {
                record.Seed = Seed(random ?? DefaultRandom());
                record.TableSeed = record.Seed ^ GalleryTableSeed;
            }
            record.TableSeed ??= record.Seed ^ GalleryTableSeed;
            return new OrderTableOpening(board.StainedGlass, board.Cut, record.Size, record.ShortScale,
                Setup(s, c, record, keptDirt), Tools(s, c, 0, true), BenchTableOptions.From(s, c));
        }

        // HTML: c = (n ^ 2654435769) >>> 0.
        private const uint GalleryTableSeed = 2654435769u;

        // D09 · HTML: new C7 lê as opções da mesa e do ofício.
        private static TableSetup Setup(GameState s, IGameContent c, BenchOrderRecord record,
            IReadOnlyDictionary<int, string> keptDirt) => new TableSetup
        {
            Seed = record.TableSeed!.Value,
            PieceSeed = record.Seed!.Value,
            KeptDirt = keptDirt,
            Saved = record.Table,
            Rotation = OptionsFlow.Value(s, c, "mesa.rotacao") == "ligada",
            Flips = OptionsFlow.Value(s, c, "mesa.viradas") == "ligada",
            Clusters = OptionsFlow.Value(s, c, "mesa.blocos") == "ligados",
            Snap = Snap(OptionsFlow.Value(s, c, "mesa.encaixe")),
            ManualSeparation = OptionsFlow.Value(s, c, "oficio.separacao") == "manual",
            Reference = Reference(OptionsFlow.Value(s, c, "mesa.referencia")),
        };

        private static BenchToolOptions Tools(GameState s, IGameContent c, int index, bool free)
        {
            var solo = OptionsFlow.IsPurist(s);
            var queue = ToolIntroSetup.QueueOn(solo);
            return new BenchToolOptions(
                BenchToolOptions.Access(OptionsFlow.Value(s, c, "mesa.localizador")),
                BenchToolOptions.Access(OptionsFlow.Value(s, c, "mesa.lupa")),
                BenchToolOptions.Access(OptionsFlow.Value(s, c, "mesa.bandejas")),
                s.PlayStyle == PlayStyle.Cozy)
            {
                Free = free,
                Level = Math.Max(index, s.ToolLevel),
                Intro = queue,
                Tutorial = ToolIntroSetup.TutorialOn(free, index, queue, solo, s.ToolTutorialDone,
                    OptionsFlow.Value(s, c, "oficio.orientacao") == "nenhuma"),
                SoloAssembly = solo,
                GuideHand = OptionsFlow.Value(s, c, "mesa.mao_guia") == "ligada",
                Challenge = BenchRecords.IsChallengeTable(s, c),
                CountsRecords = BenchRecords.CountsRecords(s),
                FirstOrder = !free && index == 0,
            };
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

        /// <summary>
        /// Recomeça a prancha: a mesa guardada sai e a próxima abertura sorteia outra semente (HTML: za,
        /// ftq_tirarMesaLivre(h), L.ir("T06", { …, novo: !0 })).
        /// </summary>
        public static void RestartGallery(GameState s, string boardKey) => s.GalleryTables.Remove(boardKey);

        /// <summary>
        /// Guarda a mesa da prancha <paramref name="boardKey"/> ao levantar, se ela ainda está na mesa por montar (HTML:
        /// b1 → ftq_guardarMesaLivre).
        /// </summary>
        public static bool KeepGallery(GameState s, string boardKey, BenchTableSave table)
        {
            if (table == null || s.ActiveBoard == null || s.ActiveBoard.Key != boardKey ||
                s.ActiveBoard.Stage != BoardStage.Card) return false;
            if (!s.GalleryTables.TryGetValue(boardKey, out var record)) return false;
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
