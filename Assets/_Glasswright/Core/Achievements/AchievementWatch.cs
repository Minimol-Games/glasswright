using System;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Achievements
{
    /// <summary>
    /// D11 · percebe as conquistas cumpridas, guarda cada uma no estado com o dia e avisa uma única vez. Quem ouve é a
    /// plataforma (a Steam, no futuro); na tela não aparece nada. HTML: G0, io.
    /// </summary>
    public sealed class AchievementWatch
    {
        private static readonly AchievementId[] All = (AchievementId[])Enum.GetValues(typeof(AchievementId));

        private readonly GameState _state;
        private readonly IGameContent _content;

        /// <summary>O que o save já cumpria entra sem aviso (HTML: G0(true) ao abrir o jogo).</summary>
        public AchievementWatch(GameState state, IGameContent content)
        {
            _state = state;
            _content = content;
            Check(false);
        }

        /// <summary>Uma conquista acabou de ser adquirida.</summary>
        public event Action<AchievementId> Unlocked;

        /// <summary>Confere as que faltam; no HTML, a cada vez que o jogo é salvo.</summary>
        public void Check() => Check(true);

        private void Check(bool announce)
        {
            foreach (var id in All)
            {
                if (_state.Achievements.ContainsKey(id) || !AchievementRules.IsMet(id, _state, _content)) continue;
                _state.Achievements.Add(id, _state.Day);
                if (announce) Unlocked?.Invoke(id);
            }
        }
    }
}
