using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.Options;
using Glasswright.Core.State;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D09 · as opções do jogo que a mesa da encomenda lê fora da abertura (<see cref="TableSetup"/>) e das ferramentas:
    /// o que a casa faz sozinha (Ofício), o jeito dos gestos (acesso) e o que a mesa mostra. HTML: os f.opcao(…) da
    /// tela da bancada, da V7 (solda), do ftq_polir e da gw10_mesaCorte.
    /// </summary>
    public sealed class BenchTableOptions
    {
        /// <summary>As juntas fecham sozinhas (HTML: oficio.solda "automatica").</summary>
        public bool AutomaticSolder { get; set; }

        /// <summary>A primeira solda do jogo é curta, com 5 juntas-chave (HTML: flags.primeiraSolda → curto).</summary>
        public bool ShortSolder { get; set; }

        /// <summary>O tutorial da solda, até a primeira gota (HTML: !flags.gwSoldaTut).</summary>
        public bool SolderTutorial { get; set; }

        /// <summary>À mão, a casa passa o pano ou sem polimento (HTML: oficio.polimento).</summary>
        public PolishMode Polish { get; set; }

        /// <summary>As peças chegam cortadas, direto aos montes (HTML: oficio.corte "automatica").</summary>
        public bool HouseCuts { get; set; }

        /// <summary>Limpar e soldar com um clique (HTML: acesso.gestos_clique "ligado").</summary>
        public bool ClickGestures { get; set; }

        /// <summary>O tempo dos gestos da solda (HTML: acesso.tempo_gestos).</summary>
        public GestureTime GestureTime { get; set; }

        /// <summary>Um toque ergue a peça contra a luz e outro desce (HTML: acesso.alternar "ligado").</summary>
        public bool ToggleHold { get; set; }

        /// <summary>Alt mostra os símbolos de cor (HTML: acesso.simbolos "ligados").</summary>
        public bool ColorSymbols { get; set; }

        /// <summary>A roda do mouse aproxima ao contrário (HTML: controles.inverter_roda "ligado").</summary>
        public bool InvertWheel { get; set; }

        /// <summary>Algumas peças do clássico têm a forma de uma figura (HTML: mesa.figuras "ligadas").</summary>
        public bool Figures { get; set; }

        /// <summary>No radial, os anéis depois do ativo ficam esmaecidos (HTML: mesa.radial_foco "ligado").</summary>
        public bool RadialFocus { get; set; }

        /// <summary>O contador de peças na barra do topo (HTML: mesa.contador "ligado").</summary>
        public bool Counter { get; set; }

        /// <summary>A mesa de luz acesa sob o vidro (HTML: mesa.luz "ligada").</summary>
        public bool LightTable { get; set; }

        /// <summary>A silhueta do vitral no tabuleiro (HTML: mesa.silhueta, menos "escondido").</summary>
        public bool Silhouette { get; set; }

        /// <summary>O lugar certo brilha com a peça perto (HTML: mesa.brilho "ligado").</summary>
        public bool RightSpotGlow { get; set; }

        /// <summary>
        /// Na primeira encomenda e no tutorial o lugar brilha mesmo com a opção desligada, menos no Desafio (HTML:
        /// ftxA_contorno).
        /// </summary>
        public bool FirstTableGlow { get; set; }

        /// <summary>Contorno claro nas peças e a madeira mais clara (HTML: acesso.contraste_ui "ligado", p9).</summary>
        public bool HighContrast { get; set; }

        /// <summary>O canto que as peças evitam ao espalhar (HTML: streamer.canto).</summary>
        public CameraCorner CameraCorner { get; set; }

        /// <summary>Menos brilho na mesa e na solda, e o tampo sem inclinação (HTML: R.baixoConsumo).</summary>
        public bool LowPower { get; set; }

        /// <summary>A câmera, a mesa de corte e as ferramentas trocam por corte (HTML: R.movReduzido).</summary>
        public bool ReducedMotion { get; set; }

        /// <summary>As opções do jogo <paramref name="s"/> (HTML: f.opcao e f.s.flags).</summary>
        public static BenchTableOptions From(GameState s, IGameContent c)
        {
            string Value(string id) => OptionsFlow.Value(s, c, id);
            return new BenchTableOptions
            {
                AutomaticSolder = Value("oficio.solda") == "automatica",
                ShortSolder = !s.FirstSolderDone,
                SolderTutorial = !s.SolderTutorialDone,
                // HTML: ftq_temPolir, !f.soMontar() && oficio.polimento !== "pular".
                Polish = OptionsFlow.IsPurist(s) ? PolishMode.Skip : Value("oficio.polimento") switch
                {
                    "rapido" => PolishMode.Quick,
                    "pular" => PolishMode.Skip,
                    _ => PolishMode.Gesture,
                },
                HouseCuts = CraftFlow.IsAuto(s, CraftStage.Cut),
                ClickGestures = Value("acesso.gestos_clique") == "ligado",
                GestureTime = Value("acesso.tempo_gestos") switch
                {
                    "folgado" => GestureTime.Relaxed,
                    "sem_pressa" => GestureTime.NoRush,
                    _ => GestureTime.Normal,
                },
                ToggleHold = Value("acesso.alternar") == "ligado",
                ColorSymbols = Value("acesso.simbolos") == "ligados",
                InvertWheel = Value("controles.inverter_roda") == "ligado",
                Figures = Value("mesa.figuras") != "desligadas",
                RadialFocus = Value("mesa.radial_foco") == "ligado",
                Counter = Value("mesa.contador") == "ligado",
                LightTable = Value("mesa.luz") == "ligada",
                Silhouette = Value("mesa.silhueta") != "escondido",
                RightSpotGlow = Value("mesa.brilho") == "ligado",
                FirstTableGlow = s.TableLevel != TableLevel.Challenge,
                HighContrast = OptionsCatalog.IsHighContrast(s, c),
                CameraCorner = Value(OptionsCatalog.CameraCorner) switch
                {
                    "inf_dir" => CameraCorner.BottomRight,
                    "inf_esq" => CameraCorner.BottomLeft,
                    "sup_dir" => CameraCorner.TopRight,
                    _ => CameraCorner.None,
                },
                LowPower = OptionsCatalog.IsLowPower(s, c),
                ReducedMotion = OptionsCatalog.IsMotionReduced(s, c),
            };
        }
    }
}
