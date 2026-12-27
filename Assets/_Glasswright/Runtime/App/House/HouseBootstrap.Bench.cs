using System;
using System.Collections.Generic;
using Glasswright.Bench.Table;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Core.Windows;
using Glasswright.Framework.Input;
using Glasswright.Framework.Picking;
using Glasswright.UI.Hud;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;

namespace Glasswright.App.House
{
    /// <summary>
    /// A bancada aberta pela mesa da oficina: a cena da bancada entra por cima da casa, a câmera e o HUD da casa somem, a
    /// mesa abre a encomenda corrente e "Levantar da mesa" (na pausa) volta à oficina. HTML: GW.station (mesa),
    /// GW.benchFromHouse, GW.openBench, GW.closeBench(!1), GW.benchPause.
    /// </summary>
    public sealed partial class HouseBootstrap
    {
        private const string TableStation = "mesa";

        [Header("Bancada (C13, D01; HTML: GW.openBench)")]
        [Tooltip("A cena da bancada, carregada por cima da casa (precisa estar na lista de cenas do build).")]
        [SerializeField] private string _benchScene = "Bench";

        [Tooltip("A legenda do vitral montado (HTML: 6ded2262, {0} = NV.painelTxt()).")]
        [SerializeField] private LocalizedString _benchBuilt;

        [Tooltip("\"1 painel\" e \"{0} painéis\" (HTML: NV.painelTxt, 2887b95f).")]
        [SerializeField] private LocalizedString[] _panelCount = new LocalizedString[2];

        [Tooltip("A confirmação do Recomeçar vitral: a pergunta, o Recomeçar e o Cancelar (HTML: #gwPauseConf).")]
        [SerializeField] private LocalizedString[] _pauseRestart = new LocalizedString[3];

        [Tooltip("As peças da linha da pausa na bancada, \"{0} de {1}\" (HTML: B-17, bc.done de bc.n).")]
        [SerializeField] private LocalizedString _benchPieces;

        [Tooltip("O botão \"↑ Levantar da mesa\" no canto da bancada (HTML: #gwBenchBack).")]
        [SerializeField] private BenchBackView _benchBack;

        [SerializeField] private LocalizedString _benchBackText;

        private IDisposable _benchLayer;
        private Scene _benchSceneLoaded;
        private bool _benchOpening;

        /// <summary>A bancada está aberta (HTML: GW.mode === "bench").</summary>
        internal bool BenchOpen { get; private set; }

        /// <summary>A mesa da bancada aberta, ou null.</summary>
        internal TablePiecesPreview Bench { get; private set; }

        /// <summary>A encomenda da mesa aberta (HTML: GW.allow).</summary>
        internal string BenchOrder { get; private set; }

        // HTML: GW.station(n), a mesa vai direto à bancada com a encomenda corrente e os painéis ainda por montar.
        private bool TryOpenBench(Hotspot h)
        {
            if (Navigation.Current != RoomIds.Workshop || _house.Current.StationId(h) != TableStation) return false;
            if (State.Panels == PanelsLocation.Table && State.CurrentOrder != null)
            {
                CarryPanelsToYard();
                return true;
            }
            if (State.Panels != PanelsLocation.None || State.CurrentOrder == null) return false;
            OpenBench();
            return true;
        }

        /// <summary>
        /// Abre a bancada na encomenda corrente: carrega a cena da bancada por cima, desliga a câmera e o HUD da casa e
        /// abre a mesa com o que o Core calcula (HTML: GW.benchFromHouse → GW.openBench → L.ir("T06", { enc })). A
        /// descida da câmera até a mesa e o fundido ficam com os tweens (decisão 6).
        /// </summary>
        internal void OpenBench() => OpenBenchOn(State.CurrentOrder, null);

        // A mesa é da encomenda ou da prancha da galeria (HTML: GW.allow, o eid ou "gal").
        private async void OpenBenchOn(string id, GalleryBoard board)
        {
            if (id == null && board == null || BenchOpen || _benchOpening) return;
            _benchOpening = true;
            _benchLayer ??= Owner.Open(InputLayer.Bench);
            Unzoom();
            try
            {
                await SceneManager.LoadSceneAsync(_benchScene, LoadSceneMode.Additive);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            _benchOpening = false;
            _benchSceneLoaded = SceneManager.GetSceneByName(_benchScene);
            Bench = FindBench(_benchSceneLoaded);
            if (Bench == null)
            {
                Debug.LogError($"A cena {_benchScene} não tem a mesa da bancada.");
                CloseBench();
                return;
            }
            BenchOpen = true;
            _benchSuspended = false;
            BenchOrder = id;
            BenchBoard = board;
            Bench.Init(State);
            ShowShortcuts(_benchSceneLoaded.GetRootGameObjects());
            Bench.OrderFinished += OnBenchOrderFinished;
            if (_benchBack != null)
            {
                _benchBack.Clicked += OnBenchBackClicked;
                _benchBack.Show(true, Text(_benchBackText));
            }
            _house.SetCameraActive(false);
            SetHouseHudVisible(false);
            ShowTable(null);
        }

        // HTML: gr, o título e a linha do cliente (na prancha, o desenho e "Galeria Pembroke").
        private void ShowTable(IReadOnlyDictionary<int, string> keptDirt)
        {
            var o = BenchBoard != null
                ? BenchOpeningFlow.OpenGallery(State, _content, null, keptDirt)
                : BenchOpeningFlow.Open(State, _content, BenchOrder, null, keptDirt);
            Bench.OpenOrder(o.StainedGlass, o.Cut, o.Size ?? _content.NominalSize(BenchOrder), o.ShortScale, o.Setup, o.Tools,
                o.Options, BenchBoard != null ? State.GalleryTables[BenchBoard.Key] : State.BenchOrders[BenchOrder],
                BenchTitle(), BenchBoard != null ? GalleryTable(GalleryTableText.Header) : OrderClient(BenchOrder));
        }

        private string BenchTitle() => BenchBoard != null ? StainedGlassName(BenchBoard.StainedGlass) : OrderTitle(BenchOrder);

        // A mesa fica num objeto da raiz da cena da bancada (a instância do prefab Bench_Session).
        private static TablePiecesPreview FindBench(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.TryGetComponent<TablePiecesPreview>(out var bench)) return bench;
            return null;
        }

        /// <summary>
        /// Levanta da mesa sem acabar: a cena da bancada sai, a casa volta na oficina com a câmera e o HUD (HTML:
        /// GW.closeBench(!1)). A mesa fica guardada no registro da encomenda, para voltar ao mesmo ponto.
        /// </summary>
        internal async void CloseBench()
        {
            if (Bench != null)
            {
                Bench.OrderFinished -= OnBenchOrderFinished;
                KeepTable(); // HTML: sair → b1
            }
            if (_benchBack != null)
            {
                _benchBack.Clicked -= OnBenchBackClicked;
                _benchBack.Show(false);
            }
            BenchOpen = false;
            Bench = null;
            BenchOrder = null;
            BenchBoard = null;
            _house.SetCameraActive(true);
            SetHouseHudVisible(true);
            if (Navigation.Current != RoomIds.Workshop) Navigation.Enter(RoomIds.Workshop);
            _benchLayer?.Dispose();
            _benchLayer = null;
            if (_benchSceneLoaded.IsValid() && _benchSceneLoaded.isLoaded)
            {
                var scene = _benchSceneLoaded;
                _benchSceneLoaded = default;
                try
                {
                    await SceneManager.UnloadSceneAsync(scene);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        private void OnBenchOrderFinished() => FinishBench();

        // HTML: #gwBenchBack → GW.closeBench(!1); com a pausa aberta o véu dela cobre o botão.
        private void OnBenchBackClicked()
        {
            if (_pause != null && _pause.Shown || _optionsLayer != null) return;
            CloseBench();
        }

        /// <summary>
        /// A bancada acabou o vitral da encomenda: ele fica montado, os painéis na mesa, a casa volta à oficina e a
        /// legenda manda ao caixote (HTML: GW.benchDone → GW.closeBench(!0) → NV.benchFinished). A subida da câmera, o
        /// som A04 e o destaque do cavalete ficam com os tweens e o áudio (decisão 6).
        /// </summary>
        internal void FinishBench()
        {
            if (!BenchOpen) return;
            if (BenchBoard != null)
            {
                GalleryFlow.CompleteOnBench(State);
                CloseBench();
                AskWhereThePanelGoes();
                return;
            }
            ProductionFlow.CompleteOnBench(State);
            CloseBench();
            ProductionFlow.PullSheet(State, "cav"); // HTML: v7 BUG-1, o cavalete não fica sob o lençol
            SyncSheets();
            ShowPlain(Format(_benchBuilt, PanelCountText(WindowPanels.Count(
                _content.StainedGlassShape(_content.OrderStainedGlass(State.CurrentOrder)).Height))));
            AskForTheCrate();
        }

        /// <summary>
        /// "Levar ao caixote": os painéis montados saem da mesa para o cavalete do pátio, acesos, e a casa vai ao pátio
        /// com o foco no caixote (HTML: GW.station (mesa com de.panels === "mesa") → NV.cavIr). O som A09 fica com o
        /// áudio (decisão 6).
        /// </summary>
        internal void CarryPanelsToYard()
        {
            if (!ProductionFlow.CarryToYard(State)) return;
            Unzoom();
            Navigation.Enter(RoomIds.Yard);
            var crate = _house.Current != null ? _house.Current.Station(CrateStation) : null;
            if (crate != null) _input.Focus(crate);
            RefreshMarker();
        }

        private const string CrateStation = "caixote";

        // HTML: NV.painelTxt, "1 painel" ou "{0} painéis".
        internal string PanelCountText(int n) =>
            n > 1 ? Format(_panelCount[1], n) : Text(_panelCount[0]);

        /// <summary>
        /// Recomeça o vitral da mesa aberta: a sementeMesa é sorteada de novo, a sujeira limpa continua limpa e a mesa
        /// abre do zero (HTML: GW.benchRestart → inst.recomecar → za: F.sementeMesa = e5(), L.ir("T06", { enc, novo,
        /// sujeiraMantida })).
        /// </summary>
        internal void RestartBench()
        {
            if (!BenchOpen || Bench == null) return;
            var kept = Bench.Table?.CurrentDirt();
            if (BenchBoard != null) BenchOpeningFlow.RestartGallery(State, BenchBoard.Key);
            else BenchOpeningFlow.Restart(State, BenchOrder);
            ShowTable(kept);
        }

        // HTML: B-17, na bancada a linha de estado mostra o título da encomenda, as peças encaixadas e a data curta.
        private string BenchPauseMeta()
        {
            var title = BenchTitle();
            if (string.IsNullOrEmpty(title)) return null;
            var table = Bench != null ? Bench.Table : null;
            var done = 0;
            if (table != null) foreach (var p in table.Pieces) if (p.Placed) done++;
            var pieces = table != null ? " \u00B7 " + Format(_benchPieces, done, table.Pieces.Count) : "";
            return title + pieces + " <color=#9A7432><b>\u00B7</b></color> " + ShortDate(State.Day);
        }

        // HTML: GW.benchPause, Esc (ou Start) na bancada abre a pausa da casa com o "Levantar da mesa".
        private void UpdateBench()
        {
            SuspendBench(_pauseLayer != null || _optionsLayer != null);
            if (_pause == null || _pause.Shown || _optionsLayer != null) return;
            UpdateLowPowerHint();
            if (Pressed(_back) && !BackspaceIsAShortcut() || Pressed(_benchPauseKey) || (Gamepad.current?.startButton.wasPressedThisFrame ?? false))
                OpenBenchPause();
        }

        // O Backspace também volta na casa; na mesa ele pode ser a tecla de outra ação.
        private bool BackspaceIsAShortcut() => (Keyboard.current?.backspaceKey.wasPressedThisFrame ?? false) &&
            Shortcuts.ActionOf(State, "backspace") is string id && id != Shortcuts.Pause;

        private bool _benchSuspended;

        // A mesa não ouve teclas nem ponteiro com a pausa ou as Opções por cima (HTML: o iframe perde o foco).
        private void SuspendBench(bool on)
        {
            if (_benchSuspended == on) return;
            _benchSuspended = on;
            foreach (var root in _benchSceneLoaded.GetRootGameObjects())
            foreach (var reader in root.GetComponentsInChildren<ISuspendable>(true))
                reader.Suspended = on;
        }

        private void OpenBenchPause()
        {
            if (_pauseLayer != null) return;
            _pause.SetTexts(Text(_pauseTitle), Array.ConvertAll(_pauseButtons, Text), Text(_pauseSafe), Text(_pauseHelp));
            if (_pauseRestart.Length >= 3)
                _pause.SetRestartTexts(Text(_pauseRestart[0]), Text(_pauseRestart[1]), Text(_pauseRestart[2]));
            _pauseLayer = Owner.Open(InputLayer.Pause);
            _pause.Closed += OnPauseClosed;
            _pause.Show(PauseMetaText(), OnPauseChoice, true);
        }

        // HTML: body.gwBenchVeu e a bancada por cima escondem o HUD da casa.
        private void SetHouseHudVisible(bool on)
        {
            _captions?.SetVisible(on);
        }
    }
}
