using System;
using System.Collections.Generic;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Framework.Picking;
using Glasswright.House;
using Glasswright.UI.House;
using Glasswright.UI.Hud;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // C17 · o gramofone de perto: trocar de disco, levantar e pousar a agulha e dar corda (HTML: ln("vitrola")).
    public sealed partial class HouseBootstrap
    {
        [Header("Gramofone (C17)")]
        [Tooltip("5f1184d0: \"Tocar “{0}”\"")]
        [SerializeField] private LocalizedString _recordPlayVerb;

        [Tooltip("67aefd1f: \"Pedir pelo catálogo\"")]
        [SerializeField] private LocalizedString _recordVacantVerb;

        [Tooltip("68e87a71: \"Fora da demo\"")]
        [SerializeField] private LocalizedString _recordNotInDemoVerb;

        [Tooltip("7e5fe89c: \"A caminho · chega {0}\"")]
        [SerializeField] private LocalizedString _recordComing;

        [Tooltip("22e7245a: \"Pousar a agulha\"")]
        [SerializeField] private LocalizedString _needleDownVerb;

        [Tooltip("26719f88: \"Folhear o catálogo\"")]
        [SerializeField] private LocalizedString _catalogueVerb;

        [Tooltip("51ec8d96: \"Levantar a agulha\"")]
        [SerializeField] private LocalizedString _needleUpVerb;

        [Tooltip("f3665c88: \"Dar corda de novo\"")]
        [SerializeField] private LocalizedString _windVerb;

        [Tooltip("778b6615: \"Ver o disco que toca\"")]
        [SerializeField] private LocalizedString _easelPlayingVerb;

        [Tooltip("4d8dff70: \"Ver o disco no prato\"")]
        [SerializeField] private LocalizedString _easelStoppedVerb;

        [Tooltip("f4460114: \"Tocando: {0}.\"")]
        [SerializeField] private LocalizedString _nowPlaying;

        [Tooltip("a55e8880: \" A corda está no fim.\"")]
        [SerializeField] private LocalizedString _springTired;

        [Tooltip("89f45de8: \"Os três discos desta demo já estão no gabinete…\"")]
        [SerializeField] private LocalizedString _cabinetFull;

        [Tooltip("9548d021: \"{0} de 12 discos do catálogo no gabinete. O catálogo do Anjo Escrevente está em cima…\"")]
        [SerializeField] private LocalizedString _cabinetCount;

        [Tooltip("7c7e92ef: \"Lugar vago.\"")]
        [SerializeField] private LocalizedString _recordVacant;

        [Tooltip("68c86c64: \"Este disco vem no jogo completo.\"")]
        [SerializeField] private LocalizedString _recordNotInDemo;

        [Tooltip("db0e7465: \"Baixe a agulha sobre o disco\"")]
        [SerializeField] private LocalizedString _needleHint;

        [Tooltip("00312bac: \"Para trocar de disco, escolha outro envelope\"")]
        [SerializeField] private LocalizedString _changeHint;

        [Tooltip("1f0fc9af: \"Trocar disco\"")]
        [SerializeField] private LocalizedString _pillChangeRecord;

        [Tooltip("As capas: N.º {0}, da casa (82b9e592), vago, a caminho (slot_vago_cartao e slot_a_caminho_cartao).")]
        [SerializeField] private LocalizedString _sleeveNumber;
        [SerializeField] private LocalizedString _sleeveHouse;
        [SerializeField] private LocalizedString _sleeveVacant;
        [SerializeField] private LocalizedString _sleeveComing;

        [Tooltip("A placa do cavalete: TOCANDO AGORA (c0fa14e8) e NO PRATO (3d4eb6b3).")]
        [SerializeField] private LocalizedString _platePlaying;
        [SerializeField] private LocalizedString _plateStopped;

        [Tooltip("dd812a57: \"Catálogo de\"")]
        [SerializeField] private LocalizedString _catalogueOf;

        [Tooltip("A marca na capa da revista, em duas linhas.")]
        [SerializeField] private LocalizedString _catalogueBrand;

        [Tooltip("\"Primavera, 1907\", na capa da revista.")]
        [SerializeField] private LocalizedString _catalogueSeason;

        [SerializeField] private RecordInfoText[] _recordInfo = new RecordInfoText[0];

        private bool _crankShown;

        /// <summary>A corda do gramofone, que não vai para o save (HTML: GWgramTick).</summary>
        internal GramophoneSpring Spring { get; } = new GramophoneSpring();

        internal GramophoneView Gramophone { get; private set; }

        internal GramophonePaperView GramophonePapers { get; private set; }

        private bool SpringTired => Spring.IsTired(State.PlayStyle == PlayStyle.Cozy);

        private int RecordOnPlatterIndex => Math.Max(0, RecordIndex(State.RecordOnPlatter));

        // HTML: a corda gasta fora da bancada e com o jogo sem pausa.
        private void TickSpring()
        {
            if (_pause == null || !_pause.Shown) Spring.Advance(Time.unscaledDeltaTime);
        }

        // HTML: enter e o SV.enter da v8.
        private void EnterGramophone(GramophoneView view, GramophonePaperView papers)
        {
            Gramophone = view;
            GramophonePapers = papers;
            RecordsFlow.Init(State);
            papers.ShowCatalogue(Text(_catalogueBrand), Text(_catalogueOf), Text(_catalogueSeason));
            FillSleeves();
            view.TurnCrank(0);
            SyncGramophone(null);
            if (State.RecordPlaying) ShowPlain(NowPlaying() + (SpringTired ? Text(_springTired) : ""));
            else ShowPlain(RecordCabinet.IsFull(State, _content) ? Text(_cabinetFull) : Format(_cabinetCount, RecordCabinet.CatalogCount(State)));
        }

        private void FillSleeves()
        {
            for (var i = 0; i < Gramophone.SleeveCount; i++) FillSleeve(i);
        }

        // HTML: aw, GWL8env e GWL8slotTx.
        private void FillSleeve(int index)
        {
            var id = _content.Records[index];
            var spot = Gramophone.Sleeve(index);
            var number = Format(_sleeveNumber, index);
            switch (RecordCabinet.Slot(State, _content, id))
            {
                case RecordSlotKind.Owned:
                    GramophonePapers.ShowOwned(index, index == 0 ? Text(_sleeveHouse) : number, RecordTitle(id));
                    spot.SetVerb(With(_recordPlayVerb, RecordTitle(id)));
                    break;
                case RecordSlotKind.OnTheWay:
                    var date = ShortDate(RecordCabinet.ArrivalDay(State, id).GetValueOrDefault());
                    GramophonePapers.ShowOnTheWay(index, Text(_sleeveComing), RecordTitle(id), date);
                    spot.SetVerb(With(_recordComing, date));
                    break;
                case RecordSlotKind.Vacant:
                    GramophonePapers.ShowVacant(index, number, Text(_sleeveVacant));
                    spot.SetVerb(_recordVacantVerb);
                    break;
                default:
                    GramophonePapers.ShowNotInDemo(index, number);
                    spot.SetVerb(_recordNotInDemoVerb);
                    break;
            }
        }

        // O disco, a agulha, o cavalete e o que se clica (HTML: o on de cada rt).
        private void SyncGramophone(Hotspot focus)
        {
            var current = RecordOnPlatterIndex;
            var playing = State.RecordPlaying;
            Gramophone.Show(current, GramophonePapers.LabelColor(current), playing);
            GramophonePapers.ShowEasel(current, Text(playing ? _platePlaying : _plateStopped));
            Gramophone.ArmSpot.SetVerb(playing ? _needleUpVerb : _needleDownVerb);
            Gramophone.EaselSpot.SetVerb(playing ? _easelPlayingVerb : _easelStoppedVerb);
            Gramophone.CrankSpot.SetVerb(_windVerb);
            Gramophone.CatalogueSpot.SetVerb(_catalogueVerb);
            var spots = new List<Hotspot>();
            if (playing)
                for (var i = 0; i < Gramophone.SleeveCount; i++)
                    if (i != current) spots.Add(Gramophone.Sleeve(i));
            _crankShown = SpringTired;
            if (_crankShown) spots.Add(Gramophone.CrankSpot);
            spots.Add(Gramophone.ArmSpot);
            spots.Add(Gramophone.EaselSpot);
            spots.Add(Gramophone.CatalogueSpot);
            _input.SetHotspots(spots);
            if (_crankShown) _input.SetGesture(new CrankGesture(Gramophone, WindSpring));
            // HTML: Qn, a tela nunca fica sem foco: a manivela cansada, a agulha parada ou a primeira capa.
            _input.Focus(focus != null && spots.Contains(focus) ? focus
                : _crankShown ? Gramophone.CrankSpot : playing ? spots[0] : Gramophone.ArmSpot);
            _captions.ShowScreenHint(!playing ? Text(_needleHint) : State.OwnedRecords.Count > 1 ? Text(_changeHint) : "");
        }

        // HTML: update, a capa sob o cursor sobe; a manivela responde assim que a corda cansa.
        private void UpdateGramophone()
        {
            if (Navigation.Screen != ScreenIds.Gramophone || Gramophone == null) return;
            if (SpringTired != _crankShown) SyncGramophone(_input.Focused);
            Gramophone.Raise(Gramophone.SleeveOf(_input.Focused));
        }

        private void WindSpring()
        {
            Spring.Wind();
            Gramophone.TurnCrank(0);
            SyncGramophone(Gramophone.ArmSpot);
        }

        private void ActOnGramophone(Hotspot h)
        {
            if (h == Gramophone.ArmSpot) MoveNeedle();
            else if (h == Gramophone.EaselSpot) ShowPlain(RecordOnTheEasel());
            else if (h == Gramophone.CatalogueSpot) OpenCatalogue();
            else if (Gramophone.SleeveOf(h) is var index and >= 0) TakeSleeve(index);
        }

        // HTML: os dois rt de a.arm.
        private void MoveNeedle()
        {
            if (GramophoneFlow.LiftNeedle(State))
            {
                if (Reading.Active != null) Reading.Close(Time.realtimeSinceStartupAsDouble);
            }
            else
            {
                GramophoneFlow.LowerNeedle(State);
                ShowPlain(NowPlaying());
            }
            Spring.Wind();
            SyncGramophone(Gramophone.ArmSpot);
        }

        // HTML: o tap de cada capa. A divisória vaga abre o catálogo na página do disco dela (E04).
        private void TakeSleeve(int index)
        {
            var id = _content.Records[index];
            switch (RecordCabinet.Slot(State, _content, id))
            {
                case RecordSlotKind.Owned:
                    if (!GramophoneFlow.Choose(State, id)) return;
                    Spring.Wind();
                    SyncGramophone(null);
                    ShowPlain(NowPlaying());
                    break;
                case RecordSlotKind.OnTheWay:
                    ShowPlain(Format(_recordComing, ShortDate(RecordCabinet.ArrivalDay(State, id).GetValueOrDefault())));
                    break;
                case RecordSlotKind.Vacant:
                    OpenCatalogue(id);
                    break;
                default:
                    ShowPlain(Text(_recordNotInDemo));
                    break;
            }
        }

        private string NowPlaying() => Format(_nowPlaying, RecordTitle(State.RecordOnPlatter));

        // HTML: o tap do cavalete, "<b>título</b> · formação<br><i>selo</i>".
        private string RecordOnTheEasel()
        {
            var info = RecordInfo(State.RecordOnPlatter);
            return "<b>" + RecordTitle(State.RecordOnPlatter) + "</b> · " + Text(info.Players) + "\n<i>" + Text(info.Label) + "</i>";
        }

        private int RecordIndex(string id)
        {
            for (var i = 0; i < _content.Records.Count; i++)
                if (_content.Records[i] == id) return i;
            return -1;
        }

        private string RecordTitle(string id) => Names(_recordNames, new List<string> { id })[0];

        private static LocalizedString With(LocalizedString format, params object[] args) =>
            new LocalizedString(format.TableReference, format.TableEntryReference) { Arguments = args };

        // HTML: pills da vitrola.
        private bool CanChangeRecord =>
            Navigation.Screen == ScreenIds.Gramophone && State.RecordPlaying && State.OwnedRecords.Count > 1;
    }
}
