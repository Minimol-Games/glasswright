using Glasswright.Core.Achievements;

namespace Glasswright.App.House
{
    // D11 · as conquistas: a casa confere e o AchievementWatch avisa. A camada da Steam vai ouvir o Unlocked.
    public sealed partial class HouseBootstrap
    {
        /// <summary>Quem avisa das conquistas adquiridas.</summary>
        internal AchievementWatch Achievements { get; private set; }

        private void StartAchievements() => Achievements = new AchievementWatch(State, _content);
    }
}
