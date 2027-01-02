using Glasswright.Core.Options;
using UnityEngine;

namespace Glasswright.App.House
{
    // H, A09 · as opções da tela inteira na casa e na bancada (ScreenPreferences) e quem para com o movimento reduzido.
    public sealed partial class HouseBootstrap
    {
        [Header("Imagem, leitura e cursor (H, A09)")]
        [SerializeField] private ScreenPreferences _preferences;

        private bool _reducedMotion;

        /// <summary>A correção à vista (para os testes).</summary>
        internal ScreenCorrection ShownCorrection => _preferences.ShownCorrection;

        /// <summary>O desenho do cursor; nulo no cursor do sistema (para os testes).</summary>
        internal Texture2D ShownCursor => _preferences.ShownCursor;

        internal bool ReducedMotion => _reducedMotion;

        internal bool LowPower => _preferences.LowPower;

        private void SyncPreferences()
        {
            if (_preferences == null) return;
            _preferences.Sync(State, _content, BenchOpen);
            if (_preferences.ReducedMotion == _reducedMotion) return;
            _reducedMotion = _preferences.ReducedMotion;
            if (_characters != null) _characters.ReducedMotion = _reducedMotion;
            if (_glassCo != null) _glassCo.ReducedMotion = _reducedMotion;
            _house.HoldDust(_reducedMotion);
        }
    }
}
