using System.Collections.Generic;
using Glasswright.Core.Achievements;
using Glasswright.Core.Options;

namespace Glasswright.Core.State
{
    /// <summary>
    /// A11 · o que vale para os três jogos salvos: as opções fora do Ofício e da Mesa, as teclas, as conquistas e o último
    /// espaço jogado (HTML: o save "glasswright.novademo.global", re, _global, _aplicarGlobal).
    /// </summary>
    public sealed class SharedProfile
    {
        /// <summary>O último espaço jogado, de 1 a 3 (HTML: espaco).</summary>
        public int LastSlot { get; set; } = 1;

        /// <summary>Opções de acessibilidade, imagem, controles e idioma, pelo id.</summary>
        public Dictionary<string, string> Options { get; } = new Dictionary<string, string>();

        /// <summary>As teclas de cada ação da bancada.</summary>
        public Dictionary<string, List<string>> Shortcuts { get; } = new Dictionary<string, List<string>>();

        /// <summary>As conquistas de todos os jogos salvos, com o dia de cada uma.</summary>
        public Dictionary<AchievementId, int> Achievements { get; } = new Dictionary<AchievementId, int>();

        /// <summary>O perfil como está na partida aberta (HTML: _global).</summary>
        public static SharedProfile Of(GameState s, int slot)
        {
            var profile = new SharedProfile { LastSlot = slot };
            foreach (var option in OptionsCatalog.All)
                if (IsShared(option) && s.Options.TryGetValue(option.Id, out var value))
                    profile.Options[option.Id] = value;
            foreach (var (action, keys) in s.Shortcuts) profile.Shortcuts[action] = new List<string>(keys);
            foreach (var (id, day) in s.Achievements) profile.Achievements[id] = day;
            return profile;
        }

        /// <summary>Leva o perfil para uma partida que vai abrir (HTML: _aplicarGlobal).</summary>
        public void ApplyTo(GameState s)
        {
            foreach (var option in OptionsCatalog.All)
                if (IsShared(option) && Options.TryGetValue(option.Id, out var value))
                    s.Options[option.Id] = value;
            s.Shortcuts.Clear();
            foreach (var (action, keys) in Shortcuts) s.Shortcuts[action] = new List<string>(keys);
            foreach (var (id, day) in Achievements) s.Achievements[id] = day;
        }

        private static bool IsShared(OptionEntry option) => option.Tab != OptionTab.Craft && option.Tab != OptionTab.Table;
    }
}
