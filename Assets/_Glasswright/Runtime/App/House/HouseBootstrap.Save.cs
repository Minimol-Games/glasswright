using System;
using System.Threading.Tasks;
using Glasswright.Core.Calendar;
using Glasswright.Core.Flow;
using Glasswright.Core.State;
using Glasswright.Framework.Input;
using Glasswright.Persistence;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    /// <summary>
    /// A11 · a casa grava a partida sozinha: ao trocar de cômodo ou tela, ao abrir e fechar qualquer camada, quando o dia,
    /// a lata ou a encomenda mudam, de tempos em tempos na bancada, ao perder o foco e ao sair. HTML: NV.save em cada
    /// ação, f.salvar(!0) em visibilitychange e pagehide.
    /// </summary>
    public sealed partial class HouseBootstrap
    {
        // O máximo que sair do jogo espera pela gravação.
        private const int QuitTimeoutMs = 3000;

        [Header("Save")]
        [Tooltip("De quantos em quantos segundos a mesa aberta é gravada.")]
        [SerializeField] private float _tableSaveSeconds = 20f;

        [Tooltip("A legenda da chegada, depois do cartão do primeiro dia (NV.enterHouse, GWt 2423a43c).")]
        [SerializeField] private LocalizedString _arrivalCaption;

        [Tooltip("O nome da cidade no cartão da chegada (NV.enterHouse, dayCard(\"Merrowby-on-Sea\", …)).")]
        [SerializeField] private LocalizedString _arrivalTown;

        private readonly PlayClock _playClock = new PlayClock();
        private SaveSession _session;
        private (string room, string screen, InputLayer? top, bool bench, int day, int coins, string order, PanelsLocation panels) _saveKey;
        private float _nextTableSave;
        private bool _quitting;
        private bool _quitReady;

        // A partida aberta pela cena Boot; a casa aberta direto começa vazia e não grava.
        private GameState TakeSavedState()
        {
            _session = GameBootstrap.Session;
            if (_session == null) return new GameState();
            _session.SaveFailed += OnSaveFailed;
            Application.wantsToQuit += OnWantsToQuit;
            return _session.State;
        }

        private void DisposeSave()
        {
            if (_session == null) return;
            _session.SaveFailed -= OnSaveFailed;
            Application.wantsToQuit -= OnWantsToQuit;
        }

        private static void OnSaveFailed(Exception e) => Debug.LogException(e);

        private void Start()
        {
            if (_session == null || !_session.IsNew) return;
            _session.MarkStarted();
            ShowArrival();
        }

        // HTML: NV.enterHouse(fresh): o cartão do dia 1 e, ao continuar, a legenda da chegada.
        private void ShowArrival()
        {
            if (_dayCard == null || _dayCard.Shown) return;
            _dayLayer ??= Owner.Open(InputLayer.Day);
            SetDayCardTap();
            _dayCard.Show(null, Text(_arrivalTown), LongDate(State.Day), null, () =>
            {
                _dayLayer?.Dispose();
                _dayLayer = null;
                ShowPlain(Text(_arrivalCaption));
            });
        }

        // Todo quadro: uma mudança que o HTML gravaria pede a gravação.
        private void UpdateSave()
        {
            if (_session == null) return;
            _playClock.Pass(Time.unscaledDeltaTime);
            if (PlayerActivity.ThisFrame()) _playClock.NoteInput(State);
            var key = (Navigation.Current, Navigation.Screen, Owner.Top, BenchOpen, State.Day, State.Coins, State.CurrentOrder,
                State.Panels);
            var tableDue = BenchOpen && Time.unscaledTime >= _nextTableSave;
            if (!key.Equals(_saveKey) || tableDue)
            {
                _saveKey = key;
                KeepTable();
                _session.Request();
            }
            _session.Tick();
        }

        // D04 · a mesa aberta vai para a encomenda ou a prancha dela.
        private void KeepTable()
        {
            _nextTableSave = Time.unscaledTime + _tableSaveSeconds;
            if (Bench == null) return;
            if (BenchBoard != null) BenchOpeningFlow.KeepGallery(State, BenchBoard.Key, Bench.SaveTable());
            else BenchOpeningFlow.Keep(State, BenchOrder, Bench.SaveTable());
        }

        internal Task SaveNow()
        {
            if (_session == null) return Task.CompletedTask;
            KeepTable();
            _playClock.Collect(State);
            return _session.Flush();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) _ = SaveNow();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) _ = SaveNow();
        }

        // O jogo só fecha depois de gravar (ou de 3 s).
        private bool OnWantsToQuit()
        {
            if (_quitReady) return true;
            if (!_quitting) SaveAndQuit();
            return false;
        }

        private async void SaveAndQuit()
        {
            _quitting = true;
            try
            {
                await Task.WhenAny(SaveNow(), Task.Delay(QuitTimeoutMs));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            _quitReady = true;
            Application.Quit();
        }
    }
}
