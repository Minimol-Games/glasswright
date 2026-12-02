using System.Collections.Generic;
using Glasswright.Framework.Input;
using Glasswright.Framework.Picking;
using Glasswright.Framework.Reading;
using Glasswright.UI.Hud;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;

namespace Glasswright.App.Sandbox
{
    /// <summary>
    /// Composition root da cena de teste da Fase 2: cria o dono do clique e o avanço de leitura, liga input, legendas
    /// e hotspots, e troca a língua (PT → EN → ES). Ativar um hotspot abre o texto dele como fala ou legenda.
    /// </summary>
    public sealed class SandboxBootstrap : MonoBehaviour
    {
        [SerializeField] private SceneInputDriver _input;
        [SerializeField] private CaptionView _captions;

        [Tooltip("Hotspots da cena, ligados na cena (cruzam prefabs).")]
        [SerializeField] private Hotspot[] _hotspots = new Hotspot[0];

        [Tooltip("Troca a língua (só a cena de teste; no jogo é a aba Idioma das Opções).")]
        [SerializeField] private InputActionReference _cycleLanguage;

        internal InputOwner Owner { get; private set; }

        internal ReadingAdvance Reading { get; private set; }

        internal IReadOnlyList<Hotspot> Hotspots => _hotspots;

        internal SceneInputDriver Input => _input;

        internal CaptionView Captions => _captions;

        private void Awake()
        {
            Owner = new InputOwner();
            Reading = new ReadingAdvance();
            _input.Init(Owner, Reading, _hotspots);
            _captions.Init(Reading, _input);
            foreach (var h in _hotspots) h.Activated += OnActivated;
        }

        private void OnDestroy()
        {
            foreach (var h in _hotspots)
                if (h != null) h.Activated -= OnActivated;
        }

        private void OnEnable() => _cycleLanguage?.action?.Enable();

        private void OnDisable() => _cycleLanguage?.action?.Disable();

        private void Update()
        {
            if (_cycleLanguage != null && _cycleLanguage.action.WasPressedThisFrame()) CycleLanguage();
        }

        private void OnActivated(Hotspot h)
        {
            Reading.Open(new ReadingText { Kind = h.Kind, Modal = h.Kind != ReadingKind.Caption, Body = h.Text },
                Time.realtimeSinceStartupAsDouble);
        }

        internal static void CycleLanguage()
        {
            var locales = LocalizationSettings.AvailableLocales.Locales;
            if (locales.Count == 0) return;
            var i = locales.IndexOf(LocalizationSettings.SelectedLocale);
            LocalizationSettings.SelectedLocale = locales[(i + 1) % locales.Count];
        }
    }
}
