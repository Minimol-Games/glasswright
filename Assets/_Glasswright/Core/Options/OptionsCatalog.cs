using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Options
{
    /// <summary>
    /// E11 · as opções da tela, na ordem do HTML (Data/Html/common/options-screen.json, tirado da tela rodando). Só entram
    /// as que o porte já obedece; as outras chegam com a feature delas (Docs/desvios.md).
    /// </summary>
    public static class OptionsCatalog
    {
        public const string Language = "acesso.idioma";
        public const string FullScreen = "visual.tela_cheia";
        public const string TextSize = "acesso.texto";
        public const string PrintLettering = "acesso.fonte_legivel";
        public const string TextSpacing = "acesso.espaco";
        public const string TextBackground = "acesso.fundo_texto";
        public const string HighContrast = "acesso.contraste_ui";
        public const string Cursor = "acesso.cursor";
        public const string ColorCorrection = "acesso.daltonismo";
        public const string ReducedMotion = "acesso.movimento";
        public const string LowPower = "acesso.baixo_consumo";
        public const string Brightness = "visual.brilho";
        public const string KeyboardShortcuts = "controles.atalhos";
        public const string Gamepad = "controles.controle";
        public const string CameraCorner = "streamer.canto";

        private const string Off = "desligado";

        public static IReadOnlyList<OptionEntry> All { get; } = new[]
        {
            Step("oficio.visita", "completa", "automatica"),
            Step("oficio.medicao", "completa", "automatica"),
            Step("oficio.corte", "completa", "automatica"),
            Step("oficio.limpeza", "completa", "pular"),
            Step("oficio.solda", "gesto", "automatica"),
            Step("oficio.polimento", "gesto", "rapido", "pular"),
            Step("oficio.instalacao", "completa", "pular"),
            Step("oficio.massa", "completa", "automatica"),
            new OptionEntry(OptionTab.Craft, OptionGroup.CraftOthers, "oficio.separacao", null, "automatica", "manual"),

            Behavior("mesa.luz", "ligada", "desligada"),
            Behavior("mesa.referencia", "mesa", "janela", "desligada"),
            Behavior("mesa.silhueta", "visivel", "escondido"),
            Behavior("mesa.encaixe", "tolerante", "normal", "exato"),
            Behavior("mesa.brilho", "ligado", Off),
            Behavior("mesa.rotacao", "ligada", "desligada"),
            Behavior("mesa.viradas", "ligada", "desligada"),
            Aid("mesa.bandejas", null, "ligadas", "compradas", "desligadas"),
            Aid("mesa.localizador", null, "ligado", "comprado", "desligado"),
            Aid("mesa.lupa", null, "ligada", "comprada", "desligada"),
            Aid("mesa.mao_guia", null, "ligada", "desligada"),
            Aid("mesa.contador", null, "ligado", Off),
            Aid("mesa.radial_foco", Off, "ligado", Off),

            Plain(OptionTab.Accessibility, TextSize, "100", "100", "125", "150", "175", "200"),
            Plain(OptionTab.Accessibility, PrintLettering, "desligada", "desligada", "ligada"),
            Plain(OptionTab.Accessibility, TextSpacing, "normal", "normal", "amplo"),
            Plain(OptionTab.Accessibility, TextBackground, "suave", "suave", "opaco"),
            Plain(OptionTab.Accessibility, HighContrast, Off, "ligado", Off),
            Plain(OptionTab.Accessibility, ColorCorrection, "nenhum", "nenhum", "protan", "deutan", "tritan"),
            Plain(OptionTab.Accessibility, "acesso.simbolos", "desligados", "ligados", "desligados"),
            Plain(OptionTab.Accessibility, ReducedMotion, Off, "ligado", Off),
            Plain(OptionTab.Accessibility, Cursor, "normal", "normal", "grande", "enorme"),
            Plain(OptionTab.Accessibility, "acesso.tempo_gestos", "normal", "normal", "folgado", "sem_pressa"),
            Plain(OptionTab.Accessibility, "acesso.alternar", Off, "ligado", Off),
            Plain(OptionTab.Accessibility, "acesso.gestos_clique", Off, "ligado", Off),

            Plain(OptionTab.Display, LowPower, Off, "ligado", Off),
            Plain(OptionTab.Display, CameraCorner, "nenhum", "nenhum", "inf_dir", "inf_esq", "sup_dir"),
            Plain(OptionTab.Display, Brightness, "100", "80", "90", "100", "110", "120"),
            Plain(OptionTab.Display, FullScreen, "desligada", "desligada", "ligada"),
            Plain(OptionTab.Controls, "controles.inverter_roda", Off, "ligado", Off),
            Plain(OptionTab.Controls, KeyboardShortcuts, "padrao", "remapear"),
            Plain(OptionTab.Controls, Gamepad, "ligado", "ligado", Off),
            Plain(OptionTab.Language, Language, "pt-BR", "pt-BR", "en", "es"),
        };

        // As ferramentas da loja de cada ajuda (HTML: ea).
        private static readonly Dictionary<string, string[]> Store = new Dictionary<string, string[]>
        {
            ["mesa.bandejas"] = new[] { "L01", "L02" },
            ["mesa.localizador"] = new[] { "L03" },
            ["mesa.lupa"] = new[] { "L04" },
        };

        /// <summary>Interface em alto contraste ligada (HTML: a classe alto-contraste do palco e p9).</summary>
        public static bool IsHighContrast(GameState s, IGameContent c) => OptionsFlow.Value(s, c, HighContrast) == "ligado";

        /// <summary>Modo de baixo consumo ligado (HTML: R.baixoConsumo).</summary>
        public static bool IsLowPower(GameState s, IGameContent c) => OptionsFlow.Value(s, c, LowPower) == "ligado";

        /// <summary>O jogo ouve o gamepad (HTML: Ft, controles.controle). Sem valor no save, ouve.</summary>
        public static bool IsGamepadOn(GameState s, IGameContent c) => OptionsFlow.Value(s, c, Gamepad) != Off;

        /// <summary>Movimento reduzido ligado (HTML: R.movReduzido).</summary>
        public static bool IsMotionReduced(GameState s, IGameContent c) => OptionsFlow.Value(s, c, ReducedMotion) == "ligado";

        /// <summary>As opções de uma aba, na ordem da tela.</summary>
        public static IReadOnlyList<OptionEntry> Of(OptionTab tab) => All.Where(o => o.Tab == tab).ToList();

        /// <summary>
        /// O valor "Quando tiver" ainda não faz nada: a oficina não tem a ferramenta (HTML: esmaecido, W e "compr").
        /// </summary>
        public static bool NeedsPurchase(string id, string value, ICollection<string> owned) =>
            value != null && value.StartsWith("compr") && Store.TryGetValue(id, out var tools) && !tools.Any(owned.Contains);

        private static OptionEntry Step(string id, params string[] values) =>
            new OptionEntry(OptionTab.Craft, OptionGroup.CraftSteps, id, null, values);

        private static OptionEntry Behavior(string id, params string[] values) =>
            new OptionEntry(OptionTab.Table, OptionGroup.TableBehavior, id, null, values);

        private static OptionEntry Aid(string id, string byDefault, params string[] values) =>
            new OptionEntry(OptionTab.Table, OptionGroup.TableAids, id, byDefault, values);

        private static OptionEntry Plain(OptionTab tab, string id, string byDefault, params string[] values) =>
            new OptionEntry(tab, OptionGroup.None, id, byDefault, values);
    }
}
