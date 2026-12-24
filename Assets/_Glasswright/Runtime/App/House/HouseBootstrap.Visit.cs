using System.Collections.Generic;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Framework.Picking;
using Glasswright.Framework.Reading;
using Glasswright.House;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // C08 · a visita ao cliente da cidade: a conversa, uma fala por clique, e depois a janela e o objeto de história
    // (HTML: ln("visita"), VisitSession no Core). Retrato e balão vêm com os personagens (Fase 6): por ora as falas
    // passam pelo leitor de texto.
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
            // HTML: H.CAM.front sobe com o centro da janela (cy); a capela tem o peitoril mais alto.
            if (VisitRoom != null && VisitRoom.CameraAnchor != null && view.GetComponent<HouseScreen>() is { } screen)
                _house.CutScreenPerspective(VisitRoom.CameraAnchor, screen.FieldOfView);
            // O bilhete da Ada (B16) espera as Opções (E11).
            if (Visit.Start()) CraftFlow.NoteDeferred(State, CraftStage.Visit);
            SyncVisitHotspots();
            SayVisitLine();
        }

        // HTML: GWsay(i) ou, com "A casa faz", Oe.say(NV.etapaLinha("vis")); o fim da fala chama a próxima.
        private void SayVisitLine()
        {
            var session = Visit;
            var body = session.Quick ? QuickVisitLine() : VisitLine(session.OrderId, session.Line);
            if (body == null) return;
            Reading.Open(new ReadingText
            {
                Kind = ReadingKind.Dialogue,
                Body = body,
                Last = session.IsLastLine,
                OnAdvance = () =>
                {
                    if (Visit != session || Navigation.Screen != ScreenIds.Visit) return;
                    session.Advance();
                    if (session.Finished) SyncVisitHotspots();
                    else SayVisitLine();
                },
            }, Time.realtimeSinceStartupAsDouble);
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
                Reading.Open(new ReadingText { Kind = ReadingKind.Dialogue, Body = h.Text, Last = true },
                    Time.realtimeSinceStartupAsDouble);
                return;
            }
            // HTML: "Medir a janela" → St.go("medicao").
            if (h == VisitRoom.Window && CanMeasureWindow()) Navigation.OpenScreen(ScreenIds.Measure);
        }
    }
}
