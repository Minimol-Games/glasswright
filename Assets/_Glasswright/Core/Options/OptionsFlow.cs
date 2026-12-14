using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Options
{
    /// <summary>
    /// D09 · o jeito de jogar e o nível da mesa sobre as opções de ofício e de mesa do jogo salvo (HTML: bancada
    /// f.aplicarPreset, f.aplicarMesa, f.setOpcao, f.restaurarPreset, _recalcularPreset, s8, ce, ftq_padroesOpcoes).
    /// Mudar uma opção que o jeito ou a mesa governam deixa o jogo "Personalizado", até ela voltar ao valor deles.
    /// </summary>
    public static class OptionsFlow
    {
        /// <summary>A mesa de cada jeito quando nenhuma é escolhida (HTML: s5).</summary>
        public static TableLevel DefaultTable(PlayStyle style) => style == PlayStyle.Cozy ? TableLevel.Calm : TableLevel.Normal;

        /// <summary>O jogo novo: Oficina na mesa Normal (HTML: q5, com opcoes = ce("oficina")).</summary>
        public static void Init(GameState s, IGameContent c)
        {
            s.PlayStyle = PlayStyle.Workshop;
            s.TableLevel = TableLevel.Normal;
            s.CustomPreset = false;
            s.AppliedPlayStyle = null;
            s.AppliedTableLevel = null;
            s.Options.Clear();
            foreach (var o in c.Options) s.Options[o.Id] = o.ValueFor(s.PlayStyle, s.TableLevel);
        }

        /// <summary>
        /// Usa um jeito de jogar, na mesa dada ou na mesa do jeito (HTML: aplicarPreset): refaz as opções do jeito e da
        /// mesa, tira o "Personalizado" e refaz as tardias (ftq_padroesOpcoes no evento "preset").
        /// </summary>
        public static void ApplyPreset(GameState s, IGameContent c, PlayStyle style, TableLevel? level = null)
        {
            var table = level ?? DefaultTable(style);
            foreach (var o in c.Options)
                if (o.Scope == OptionScope.Preset || o.Scope == OptionScope.Table)
                    s.Options[o.Id] = o.ValueFor(style, table);
            s.PlayStyle = style;
            s.TableLevel = table;
            s.CustomPreset = false;
            ApplyLateDefaults(s, c);
        }

        /// <summary>Troca só o nível da mesa (HTML: aplicarMesa): as opções da mesa mudam e o "Personalizado" é refeito.</summary>
        public static void ApplyTable(GameState s, IGameContent c, TableLevel level)
        {
            foreach (var o in c.Options)
                if (o.Scope == OptionScope.Table)
                    s.Options[o.Id] = o.ValueFor(s.PlayStyle, level);
            s.TableLevel = level;
            Recompute(s, c);
            ApplyLateDefaults(s, c);
        }

        /// <summary>
        /// Muda uma opção (HTML: setOpcao). Se o jeito ou a mesa a governam, o jogo fica "Personalizado" enquanto
        /// alguma delas estiver fora do valor deles.
        /// </summary>
        public static void SetOption(GameState s, IGameContent c, string id, string value)
        {
            if (s.Options.TryGetValue(id, out var current) && current == value) return;
            s.Options[id] = value;
            var o = Find(c, id);
            if (o == null || (o.Scope != OptionScope.Preset && o.Scope != OptionScope.Table)) return;
            // HTML: _recalcularPreset só emite "preset" (e o ftq_padroesOpcoes refaz as tardias) quando o jogo entra
            // ou sai do "Personalizado".
            var wasCustom = s.CustomPreset;
            Recompute(s, c);
            if (s.CustomPreset != wasCustom) ApplyLateDefaults(s, c);
        }

        /// <summary>Volta ao jeito e à mesa escolhidos (HTML: restaurarPreset).</summary>
        public static void Restore(GameState s, IGameContent c) => ApplyPreset(s, c, s.PlayStyle, s.TableLevel);

        /// <summary>
        /// Quantas opções estão fora do jeito e da mesa quando o jogo é "Personalizado"; 0 fora dele (HTML: o "N
        /// opções mudadas" das Opções, S()).
        /// </summary>
        public static int ChangedCount(GameState s, IGameContent c) =>
            s.CustomPreset ? c.Options.Count(o => Differs(s, o)) : 0;

        /// <summary>O valor de uma opção; sem ele no save, o do jeito e da mesa do jogo.</summary>
        public static string Value(GameState s, IGameContent c, string id)
        {
            if (s.Options.TryGetValue(id, out var value)) return value;
            return Find(c, id)?.ValueFor(s.PlayStyle, s.TableLevel);
        }

        /// <summary>O jogo é "Só montar" (HTML: soMontar, presetBase === "purista").</summary>
        public static bool IsPurist(GameState s) => s.PlayStyle == PlayStyle.Purist;

        // HTML: _recalcularPreset, s8.
        private static void Recompute(GameState s, IGameContent c) => s.CustomPreset = c.Options.Any(o => Differs(s, o));

        private static bool Differs(GameState s, GameOptionDefinition o)
        {
            if (o.Scope != OptionScope.Preset && o.Scope != OptionScope.Table) return false;
            s.Options.TryGetValue(o.Id, out var value);
            var expected = o.Scope == OptionScope.Table
                ? (o.TableValues.TryGetValue(s.TableLevel, out var t) ? t : null)
                : (o.PresetValues.TryGetValue(s.PlayStyle, out var p) ? p : null);
            return value != expected;
        }

        // HTML: ftq_padroesOpcoes no evento "preset": com o jeito ou a mesa novos (flags.f4.baseAplicada), refaz as
        // opções tardias; senão só preenche as que faltam.
        private static void ApplyLateDefaults(GameState s, IGameContent c)
        {
            var changed = s.AppliedPlayStyle != s.PlayStyle || s.AppliedTableLevel != s.TableLevel;
            s.AppliedPlayStyle = s.PlayStyle;
            s.AppliedTableLevel = s.TableLevel;
            foreach (var o in c.Options)
                if (o.Scope == OptionScope.Late && (changed || !s.Options.ContainsKey(o.Id)))
                    s.Options[o.Id] = o.ValueFor(s.PlayStyle, s.TableLevel);
        }

        private static GameOptionDefinition Find(IGameContent c, string id)
        {
            foreach (var o in c.Options)
                if (o.Id == id) return o;
            return null;
        }
    }
}
