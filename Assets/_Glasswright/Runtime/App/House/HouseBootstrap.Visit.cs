using System.Collections.Generic;
using Glasswright.Core.Characters;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Framework.Picking;
using Glasswright.House;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // C08 · a visita ao cliente da cidade: a conversa, uma fala por clique, e depois a janela e o objeto de história
    // (HTML: ln("visita"), VisitSession no Core). O cliente fala em cena, no balão (HouseBootstrap.Characters).
    public sealed partial class HouseBootstrap
    {
        [Header("Visita ao cliente (C08)")]
        [Tooltip("As falas de cada cliente (HTML: VIS[eid].ante).")]
        [SerializeField] private VisitLines[] _visitLines = new VisitLines[0];

        [Tooltip("cfe4bbec: \"{0} contou o que quer. Falta medir.\" (NV.ETAPA.vis, com \"A casa faz\").")]
        [SerializeField] private LocalizedString _visitQuick;

        /// <summary>A conversa da visita aberta (null fora da tela).</summary>
        internal VisitSession Visit { get; private set; }

        internal VisitRoom VisitRoom { get; private set; }

        internal ClientVisitView VisitView { get; private set; }

        // HTML: enter da visita.
        private void EnterVisit(ClientVisitView view)
        {
            VisitView = view;
            if (view.GetComponent<MeasureView>() is { } measure) measure.Hide();
            Visit = new VisitSession(State, State.CurrentOrder);
            VisitRoom = view.Show(Visit.Room);
            if (VisitRoom != null)
            {
                FrameClientRoom(view);
                LightClientRoom(view, ClientRoomMode.Visit);
            }
            if (Visit.Start()) LeaveCraftNote(CraftStage.Visit);
            SyncVisitHotspots();
            ShowClient(Visit.OrderId, ClientCues.Talk(Visit.OrderId, Visit.Line));
            SayVisitLine();
        }

        // HTML: H.CAM.front sobe com o centro da janela (cy) e abre na capela, que tem o peitoril mais alto.
        private void FrameClientRoom(Component view)
        {
            if (VisitRoom.CameraAnchor == null || view.GetComponent<HouseScreen>() is not { } screen) return;
            _house.CutScreenPerspective(VisitRoom.CameraAnchor, VisitRoom.FieldOfView > 0 ? VisitRoom.FieldOfView : screen.FieldOfView);
        }

        // HTML: Wo(), com a hora do dia; a tela tem a cor do céu, com intensidade 1.
        private void LightClientRoom(Component screen, ClientRoomMode mode)
        {
            var sky = VisitRoom.ApplyLight(State.Hour, mode);
            screen.GetComponent<HouseScreen>()?.ApplyAmbient(sky);
        }

        // HTML: GWsay(i) ou, com "A casa faz", Oe.say(NV.etapaLinha("vis")); o fim da fala chama a próxima.
        private void SayVisitLine()
        {
            var session = Visit;
            var body = session.Quick ? QuickVisitLine() : VisitLine(session.OrderId, session.Line);
            if (body == null) return;
            SayInBalloon(body, ClientCues.Talk(session.OrderId, session.Line), session.IsLastLine, () =>
            {
                if (Visit != session || Navigation.Screen != ScreenIds.Visit) return;
                session.Advance();
                if (session.Finished) SyncVisitHotspots();
                else SayVisitLine();
            });
        }

        private LocalizedString QuickVisitLine() =>
            new LocalizedString(_visitQuick.TableReference, _visitQuick.TableEntryReference)
            {
                Arguments = new object[] { ClientNames.First(OrderClient(Visit.OrderId)) },
            };

        private LocalizedString VisitLine(string orderId, int line)
        {
            foreach (var v in _visitLines)
                if (v != null && v.OrderId == orderId && line < v.Lines.Length) return v.Lines[line];
            return null;
        }

        // HTML: a janela e o objeto de história só com n.GWfim.
        private void SyncVisitHotspots()
        {
            var hotspots = new List<Hotspot>();
            if (VisitRoom != null && Visit.CanMeasure)
            {
                if (VisitRoom.Window != null) hotspots.Add(VisitRoom.Window);
                if (VisitRoom.Story != null) hotspots.Add(VisitRoom.Story);
            }
            _input.SetHotspots(hotspots);
            if (hotspots.Count > 0) _input.Focus(hotspots[0]);
        }

        private void ActOnVisit(Hotspot h)
        {
            if (VisitRoom == null || Visit == null || !Visit.CanMeasure) return;
            if (h == VisitRoom.Story && h.Text != null && !h.Text.IsEmpty)
            {
                // HTML: Oe.say(H.storyLine, …, v.ex.hist).
                SayInBalloon(h.Text, ClientCues.Story(Visit.OrderId), last: true);
                return;
            }
            // HTML: "Medir a janela" → St.go("medicao").
            if (h == VisitRoom.Window && CanMeasureWindow()) Navigation.OpenScreen(ScreenIds.Measure);
        }
    }
}
