using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.State;

namespace Glasswright.Core.Bench.Tools
{
    /// <summary>
    /// D10 · as ferramentas que a Ada apresenta na mesa, uma de cada vez (HTML: ftxA, ftxA_FILA, ftxA_prox,
    /// ftxA_retomar, ftxA_usou, ftxA_vis, ftxA_disp, ftxA_pronto): a fila pede o cartão de ferramenta nova (E08; a
    /// referência não tem cartão), o botão entra na barra e o bilhete fica ao lado dele até o jogador usar a ferramenta
    /// ou passar um minuto. Na primeira encomenda o tutorial de 3 peças mostra o objetivo e segura a borda até a
    /// terceira peça (HTML: ftxTut, na, is). Os tempos são em segundos, do relógio que a mesa passar.
    /// </summary>
    public sealed class ToolIntro
    {
        public const string Reference = "referencia";
        public const string Border = "borda";
        public const string Cloth = "pano";
        public const string SoftCloth = "panoMacio";
        public const string Spread = "espalhar";
        public const string Gather = "juntar";
        public const string Lead = "chumbo";
        public const string Piles = "bandejas";
        public const string Suggest = "sugerir";
        public const string PilesByColor = "montesCor";
        public const string Magnifier = "lupa";
        public const string Locator = "localizador";

        /// <summary>O cartão dos montes sugeridos sem os montes pela cor (HTML: "sugerirForma").</summary>
        public const string SuggestByShapeCard = "sugerirForma";

        /// <summary>Segundos que o bilhete espera o uso antes de a fila seguir (HTML: 6e4 ms).</summary>
        public const double Patience = 60;

        /// <summary>Peças no lugar antes de a borda ser apresentada no tutorial (HTML: v.feitas &lt; 3).</summary>
        public const int TutorialBorderPieces = 3;

        /// <summary>Atraso da primeira chamada da fila depois de a mesa ser posta (HTML: setTimeout 400).</summary>
        public const double NextAfterSetup = .4;

        /// <summary>Atraso da chamada da fila depois de uma peça encaixar (HTML: setTimeout 250).</summary>
        public const double NextAfterFit = .25;

        /// <summary>Atraso da chamada da fila depois de usar a ferramenta do bilhete (HTML: setTimeout 700).</summary>
        public const double NextAfterUse = .7;

        /// <summary>Atraso da retomada ao trocar de etapa ou voltar à mesa (HTML: setTimeout 450).</summary>
        public const double ResumeDelay = .45;

        /// <summary>A fila, em ordem; os grupos são apresentados juntos (HTML: ftxA_FILA).</summary>
        public static readonly IReadOnlyList<IReadOnlyList<string>> Queue = new[]
        {
            new[] { Reference }, new[] { Border }, new[] { Cloth }, new[] { SoftCloth }, new[] { Spread, Gather },
            new[] { Lead }, new[] { Piles }, new[] { Suggest }, new[] { PilesByColor }, new[] { Magnifier },
            new[] { Locator },
        };

        // HTML: ftxA_TAG, o id do bilhete (e do texto ada.<id>) de cada ferramenta.
        private static readonly Dictionary<string, string> Tags = new Dictionary<string, string>
        {
            { SoftCloth, "panoMacio" }, { Reference, "referencia" }, { Border, "borda" }, { Cloth, "pano" },
            { Spread, "espalhar" }, { Gather, "espalhar" }, { Lead, "chumbo" }, { Piles, "montes" },
            { Suggest, "bandejas" }, { PilesByColor, "montesCor" }, { Magnifier, "lupa" }, { Locator, "localizador" },
        };

        private readonly GameState _state;
        private readonly ToolIntroSetup _setup;
        private IReadOnlyList<string> _pending;

        public ToolIntro(GameState state, ToolIntroSetup setup)
        {
            _state = state;
            _setup = setup;
        }

        /// <summary>A fila ou o tutorial estão ligados (HTML: ftxQ || ftxTut).</summary>
        public bool On => _setup.Queue || _setup.Tutorial;

        /// <summary>O grupo com o bilhete aberto, ou null (HTML: ftxA.atual).</summary>
        public IReadOnlyList<string> Current { get; private set; }

        /// <summary>Quando o bilhete abriu (HTML: ftxA.t0).</summary>
        public double Since { get; private set; }

        /// <summary>
        /// O bilhete acabou de sair do cartão: os botões do grupo entram na barra deslizando (HTML: ftxA_mostrarTag
        /// com novo); na retomada só reaparece.
        /// </summary>
        public bool Fresh { get; private set; }

        /// <summary>O id do cartão de ferramenta nova esperando o "Entendi", ou null (HTML: ftxA.card, gwFerrCard).</summary>
        public string PendingCard { get; private set; }

        /// <summary>O id do bilhete de uma ferramenta, que é também a chave do texto ada.&lt;id&gt; (HTML: ftxA_TAG).</summary>
        public static string TagId(string tool) => Tags.TryGetValue(tool, out var tag) ? tag : tool;

        /// <summary>O id do HTML de um botão da barra (HTML: data-acao).</summary>
        public static string IdOf(BenchTool tool) => tool switch
        {
            BenchTool.Border => Border,
            BenchTool.Reference => Reference,
            BenchTool.Spread => Spread,
            BenchTool.Gather => Gather,
            BenchTool.Lead => Lead,
            BenchTool.Piles => Piles,
            BenchTool.Locator => Locator,
            BenchTool.Magnifier => Magnifier,
            _ => Cloth,
        };

        /// <summary>
        /// O botão da barra que leva o bilhete de uma ferramenta: os sugeridos e os montes pela cor no dos montes, o
        /// pano macio no do pano (HTML: ftxA_btn).
        /// </summary>
        public static BenchTool ButtonOf(string tool) => tool switch
        {
            Border => BenchTool.Border,
            Reference => BenchTool.Reference,
            Spread => BenchTool.Spread,
            Gather => BenchTool.Gather,
            Lead => BenchTool.Lead,
            Piles or Suggest or PilesByColor => BenchTool.Piles,
            Locator => BenchTool.Locator,
            Magnifier => BenchTool.Magnifier,
            _ => BenchTool.Cloth,
        };

        /// <summary>
        /// Os botões destacados como novos: os do grupo do bilhete aberto ainda não usados; o pano não (HTML: R1, nova
        /// com ftxA.atual e sem u; ftxA_mostrarTag, sem o pano).
        /// </summary>
        public IReadOnlyCollection<BenchTool> NewButtons()
        {
            if (Current == null || Current[0] == Cloth) return Array.Empty<BenchTool>();
            return Current.Where(t => !Used(t)).Select(ButtonOf).Distinct().ToArray();
        }

        /// <summary>O grupo da fila que tem a ferramenta, ou null (HTML: ftxA_grupo).</summary>
        public static IReadOnlyList<string> GroupOf(string tool) => Queue.FirstOrDefault(g => g.Contains(tool));

        /// <summary>
        /// O botão da ferramenta aparece na barra: o pano sempre, as outras só depois de apresentadas enquanto a fila
        /// corre; no tutorial sem a fila, só a referência e a borda esperam (HTML: ftxA_vis).
        /// </summary>
        public bool Visible(string tool)
        {
            if (tool == Cloth || tool == SoftCloth || !On) return true;
            if (!_setup.Queue && tool != Reference && tool != Border) return true;
            return _state.ToolIntros.ContainsKey(tool);
        }

        /// <summary>A ferramenta existe nesta mesa e pode ser apresentada (HTML: ftxA_disp, com gwCasaF()).</summary>
        public bool Available(string tool)
        {
            switch (tool)
            {
                case SoftCloth: return _setup.SoftCloth && _setup.Cleaning && _state.ToolIntros.ContainsKey(Cloth);
                case PilesByColor: return false; // HTML: na casa os montes pela cor não são apresentados.
                case Suggest:
                    return (_setup.PilesByColor || _setup.PilesByShape) && HasLevel(Piles) &&
                           _state.ToolIntros.ContainsKey(Piles);
                case Cloth: return _setup.Cleaning;
                case Reference: return _setup.ReferenceOn;
                case Locator: return _setup.LocatorAvailable && HasLevel(tool);
                case Magnifier: return _setup.MagnifierAvailable && HasLevel(tool);
                default: return HasLevel(tool);
            }
        }

        /// <summary>
        /// A mesa está no ponto de apresentar a ferramenta: nada na solda nem com a mesa acabada; o pano na
        /// preparação; a borda no montar, depois de 3 peças no tutorial; a referência sempre; o resto no montar
        /// (HTML: ftxA_pronto).
        /// </summary>
        public bool Ready(string tool, ToolIntroMoment moment)
        {
            if (moment.Stage == BenchStage.Solder || moment.Stage == BenchStage.Polish || moment.Finished) return false;
            if (tool == Cloth || tool == SoftCloth) return moment.Stage == BenchStage.Prepare;
            if (tool == Border)
                return moment.Stage == BenchStage.Assemble &&
                       !(_setup.Tutorial && moment.Done < TutorialBorderPieces);
            if (tool == Reference) return true;
            return moment.Stage == BenchStage.Assemble;
        }

        /// <summary>
        /// Anda a fila (HTML: ftxA_prox): o bilhete aberto espera um minuto sem uso e depois fica marcado como pulado;
        /// então o primeiro grupo ainda não apresentado e disponível pede o cartão, se a mesa estiver no ponto dele (um
        /// grupo fora do ponto segura a fila). A referência não tem cartão e abre o bilhete na hora.
        /// </summary>
        public void Next(ToolIntroMoment moment, double now)
        {
            if (!On || moment.Finished || moment.Blocked || PendingCard != null) return;
            var marks = _state.ToolIntros;
            if (Current != null)
            {
                if (!Current.Any(Used) && now - Since < Patience) return;
                foreach (var tool in Current)
                    if (marks.TryGetValue(tool, out var r) && !r.Used) r.Skipped = true;
                Current = null;
            }

            foreach (var group in Queue)
            {
                if (!_setup.Queue && group[0] != Reference && group[0] != Border) continue;
                if (group.All(marks.ContainsKey)) continue;
                if (!group.All(Available)) continue;
                if (!group.All(t => Ready(t, moment))) return;
                _pending = group;
                PendingCard = group[0] == Suggest && !_setup.PilesByColor ? SuggestByShapeCard : group[0];
                if (group[0] == Reference) ConfirmCard(now); // HTML: gwFerrCard("referencia") chama o cb direto.
                return;
            }
        }

        /// <summary>
        /// O "Entendi" do cartão: o grupo fica apresentado e o bilhete abre ao lado do botão (HTML: o cb do
        /// gwFerrCard).
        /// </summary>
        public void ConfirmCard(double now)
        {
            if (_pending == null) return;
            foreach (var tool in _pending) _state.ToolIntros[tool] = new ToolIntroRecord();
            Current = _pending;
            Since = now;
            Fresh = true;
            _pending = null;
            PendingCard = null;
        }

        /// <summary>
        /// Ao entrar numa etapa ou voltar à mesa: reabre o bilhete de um grupo apresentado e ainda intocado, sem
        /// cartão; senão anda a fila (HTML: ftxA_retomar).
        /// </summary>
        public void Resume(ToolIntroMoment moment, double now)
        {
            if (!On || PendingCard != null) return;
            var marks = _state.ToolIntros;
            foreach (var group in Queue)
            {
                if (group.All(marks.ContainsKey) && !group.Any(t => marks[t].Used || marks[t].Skipped) &&
                    group.All(Available))
                {
                    Current = group;
                    Since = now;
                    Fresh = false;
                    return;
                }
            }

            Next(moment, now);
        }

        /// <summary>
        /// O jogador usou uma ferramenta (HTML: ftxA_usou): o grupo apresentado fica marcado como usado; o pano com o
        /// bilhete do pano macio conta como o pano macio, e os montes com o bilhete dos sugeridos, como os sugeridos.
        /// Devolve true quando fechou o bilhete aberto (a fila anda depois de <see cref="NextAfterUse"/>).
        /// </summary>
        public bool Use(string tool)
        {
            if (!On) return false;
            var marks = _state.ToolIntros;
            var head = Current?[0];
            if (tool == Cloth && marks.TryGetValue(Cloth, out var cloth) && cloth.Used && head == SoftCloth)
                tool = SoftCloth;
            if (tool == Piles && (head == Suggest || head == PilesByColor) &&
                marks.TryGetValue(head, out var h) && !h.Used)
                tool = head;
            if (!marks.TryGetValue(tool, out var mark) || mark.Used) return false;
            foreach (var t in GroupOf(tool) ?? new[] { tool })
                if (marks.TryGetValue(t, out var r)) r.Used = true;
            if (Current == null || !Current.Contains(tool)) return false;
            Current = null;
            return true;
        }

        /// <summary>
        /// A cada quadro: com o bilhete aberto há mais de um minuto e nenhum cartão, a fila anda (HTML: ftxA_quadro).
        /// </summary>
        public void Tick(ToolIntroMoment moment, double now)
        {
            if (Current != null && PendingCard == null && now - Since > Patience) Next(moment, now);
        }

        /// <summary>
        /// Uma peça encaixou: no tutorial isso conta como usar a referência (HTML: v.cb.encaixe, ftxTut &amp;&amp;
        /// ftxA_usou("referencia")). A fila anda depois de <see cref="NextAfterFit"/>.
        /// </summary>
        public bool PieceFitted() => _setup.Tutorial && Use(Reference);

        /// <summary>
        /// O objetivo aparece no alto da mesa ao entrar no montar: só no tutorial, se ainda não foi visto, antes da
        /// primeira peça (HTML: na).
        /// </summary>
        public bool ShowObjective(int done) => _setup.Tutorial && !_state.ObjectiveSeen && done == 0;

        /// <summary>
        /// A primeira peça com o objetivo à vista: ele some de vez, e no "só montar" o tutorial acaba (HTML: is,
        /// objetivoVisto, ftxA_isso).
        /// </summary>
        public void ObjectiveDone()
        {
            _state.ObjectiveSeen = true;
            if (_setup.SoloAssembly) _state.ToolTutorialDone = true;
        }

        private bool Used(string tool) => _state.ToolIntros.TryGetValue(tool, out var r) && r.Used;

        // HTML: z5 na casa: gwNivF(e4) >= {espalhar: 1, juntar: 1, chumbo: 2, bandejas: 2}; no "só montar", sempre.
        private bool HasLevel(string tool)
        {
            if (_setup.SoloAssembly) return true;
            var need = tool switch
            {
                Spread => BenchToolbar.LevelFor(BenchTool.Spread),
                Gather => BenchToolbar.LevelFor(BenchTool.Gather),
                Lead => BenchToolbar.LevelFor(BenchTool.Lead),
                Piles => BenchToolbar.LevelFor(BenchTool.Piles),
                _ => 0,
            };
            return _setup.Level >= need;
        }
    }
}
