using System;
using Glasswright.Core.Options;
using Glasswright.Framework.Input;
using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Glasswright.App.House
{
    // E11, H · as Opções abertas pela pausa da casa e da bancada, e as teclas trocadas nos textos da mesa.
    public sealed partial class HouseBootstrap
    {
        [Header("Opções (E11)")]
        [SerializeField] private OptionsController _optionsController;

        [Tooltip("A tecla da pausa na bancada, além do Esc (HTML: pausa).")]
        [SerializeField] private InputActionReference _benchPauseKey;

        private IDisposable _optionsLayer;

        /// <summary>A tela de Opções (para os testes).</summary>
        internal OptionsView OptionsScreen => _optionsController != null ? _optionsController.View : null;

        internal void OpenOptions()
        {
            if (_optionsController == null || _optionsLayer != null) return;
            _optionsLayer = Owner.Open(InputLayer.Pause);
            _optionsController.Open(State, _content, WithGamepad, OnOptionsLeft);
        }

        // HTML: volta à casa, sem a pausa (NV.resume), ou à mesa, com as opções novas. A camada sai no quadro seguinte,
        // para a tecla que fechou a tela não chegar à casa.
        private async void OnOptionsLeft(OptionsOutcome outcome)
        {
            if (BenchOpen && outcome.Changed)
            {
                ShowShortcuts(_benchSceneLoaded.GetRootGameObjects());
                KeepTable();
                ShowTable(null);
            }
            _session?.Request();
            if (outcome.LanguageChanged && ReloadHouse()) return;
            try
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            _optionsLayer?.Dispose();
            _optionsLayer = null;
        }

        // Cartas, mapa e calendário são desenhados na língua em que a casa abriu: ela recarrega com a mesma partida (HTML:
        // GW102.idioma → location.replace). Aberta direto no Editor, a casa não tem partida para retomar.
        private bool ReloadHouse()
        {
            if (_session == null) return false;
            KeepTable();
            SceneManager.LoadScene(gameObject.scene.name);
            return true;
        }

        private string KeyName(string key) => _optionsController.KeyName(key);

        internal void ApplyShortcuts()
        {
            if (_optionsController != null) _optionsController.ApplyShortcuts(State);
        }

        // Os textos da mesa e da lição da prateleira com as teclas de agora.
        private void ShowShortcuts(params GameObject[] roots)
        {
            var labels = new ShortcutLabels(State, KeyName);
            foreach (var root in roots)
            foreach (var view in root.GetComponentsInChildren<IKeyLabels>(true))
                view.SetKeyLabels(labels);
        }
    }
}
