using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Windows;
using Glasswright.Framework.Picking;
using Glasswright.Framework.Reading;
using Glasswright.House;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // C09 · medir a janela do cliente com a fita de linho: prender a ponta, puxar, soltar e ler, uma cota por vez, e
    // guardar a ficha (HTML: ln("medicao"); as regras em MeasureSession no Core).
    public sealed partial class HouseBootstrap
    {
        [Header("Medir a janela (C09)")]
        [Tooltip("O nome de cada cota, na ordem do DimensionKind: largura, altura, nascente, flecha, raio (NV.cotas, nome).")]
        [SerializeField] private LocalizedString[] _measureNames = new LocalizedString[5];

        [Tooltip("A dica de prender a fita, por cota: largura, altura, nascente (310c5301, 896efd29, b6b61175).")]
        [SerializeField] private LocalizedString[] _measureAttachHints = new LocalizedString[3];

        [Tooltip("A dica de puxar a fita, por cota (c6cf58b9, 4450acf9, 64131c92).")]
        [SerializeField] private LocalizedString[] _measurePullHints = new LocalizedString[3];

        [Tooltip("eb6680b0: \"Medidas tiradas\"")]
        [SerializeField] private LocalizedString _measureDoneHint;

        [Tooltip("809a870c: \"A casa mede por você (Opções › Jogabilidade)\"")]
        [SerializeField] private LocalizedString _measureAutoHint;

        [Tooltip("0f98fde4: \"Prender a ponta da fita\"")]
        [SerializeField] private LocalizedString _measureAttachVerb;

        [Tooltip("91ea5100: \"Medir: {0}\"")]
        [SerializeField] private LocalizedString _measurePullVerb;

        [Tooltip("5785afe8: \"Segure e puxe a fita.\"")]
        [SerializeField] private LocalizedString _measureHoldAndPull;

        [Tooltip("03cf8d11: \"Puxe a fita até o canto da madeira e solte ali.\"")]
        [SerializeField] private LocalizedString _measurePullFurther;

        [Tooltip("a8eddcee: \"Puxe a fita até a imposta e solte ali.\"")]
        [SerializeField] private LocalizedString _measurePullToSpring;

        [Tooltip("f2d1b853: \"Faltou um pouco. Meça de novo, sem pressa.\"")]
        [SerializeField] private LocalizedString _measureShort;

        [Tooltip("c339404a: \"Passou um pouco. Meça de novo, sem pressa.\"")]
        [SerializeField] private LocalizedString _measurePast;

        [Tooltip("0a77e3cb: \"Bem no canto. A Ada ia gostar dessa.\"")]
        [SerializeField] private LocalizedString _measureExact;

        [Tooltip("58c2f2c3: \"O lápis errou um pouco. A Ada conferia duas vezes.\"")]
        [SerializeField] private LocalizedString _measureGood;

        [Tooltip("bb860260: \"Boa o bastante. A Ada conferia duas vezes.\"")]
        [SerializeField] private LocalizedString _measureFair;

        [Tooltip("3b1fe73c: \"Medida anotada: {0}.\"")]
        [SerializeField] private LocalizedString _measureNoted;

        // HTML: Bt(0.9, … n.tA.tap()), "A casa faz" começa sozinha.
        private const double MeasureAutoDelay = 0.9;

        // HTML: GWcapT, a legenda curta da leitura sai sozinha em 3,2 s.
        private const double MeasureCaptionSeconds = 3.2;

        private double _measureAutoAt = double.PositiveInfinity;
        private double _measureCaptionUntil = double.PositiveInfinity;
        private ReadingText _measureCaption;

        /// <summary>A medição aberta (null antes da primeira).</summary>
        internal MeasureSession Measuring { get; private set; }

        internal MeasureView MeasureView { get; private set; }

        private bool MeasureAuto => CraftFlow.IsAuto(State, CraftStage.Measure);

        private WindowShape OrderShape() => _content.StainedGlassShape(_content.OrderStainedGlass(State.CurrentOrder));

        // A régua e o compasso ainda não existem no porte: por ora só abrem as janelas que se medem com a fita.
        private bool CanMeasureWindow() =>
            VisitView != null && VisitView.GetComponent<MeasureView>() != null &&
            (MeasureAuto || WindowDimensions.Of(OrderShape()).All(d => d.Tool == MeasuringTool.Tape));

        // HTML: enter da medição.
        private void EnterMeasure(MeasureView view)
        {
            MeasureView = view;
            var shape = OrderShape();
            Measuring = new MeasureSession(State, shape);
            var o = VisitRoom.WindowOrigin;
            view.Show(new MeasureLayout(shape, new double2(o.x, o.y)));
            _house.CutScreenPerspective(view.CameraAnchor, view.FieldOfView);
            CloseMeasureCaption();
            _measureAutoAt = MeasureAuto ? Time.realtimeSinceStartupAsDouble + MeasureAutoDelay : double.PositiveInfinity;
            SyncMeasure();
        }

        /// <summary>Põe a cena como a sessão diz: o instrumento, o que se clica, o gesto e a dica (HTML: n.place, hint).</summary>
        private void SyncMeasure()
        {
            var m = Measuring;
            var view = MeasureView;
            var auto = MeasureAuto && m.Step == 0;
            var target = m.Done ? view.KeepSpot : auto ? view.AutoSpot : view.TapeSpot;
            view.KeepSpot.gameObject.SetActive(m.Done);
            view.AutoSpot.gameObject.SetActive(!m.Done && auto);
            view.Tape.gameObject.SetActive(!m.Done && !auto && m.Current.Tool == MeasuringTool.Tape);
            if (target == view.TapeSpot)
            {
                view.SetTape(m.Current.Kind, m.Position, 0);
                target.SetVerb(m.Attached
                    ? WithArgument(_measurePullVerb, Text(_measureNames[(int)m.Current.Kind]).ToLower(CurrentCulture()))
                    : _measureAttachVerb);
            }
            _input.SetHotspots(new List<Hotspot> { target });
            if (target == view.TapeSpot && m.Attached) _input.SetGesture(new MeasureGesture(m, view, OnMeasureReleased));
            _input.Focus(target);
            _captions.ShowScreenHint(MeasureHint(auto));
        }

        private static System.Globalization.CultureInfo CurrentCulture() =>
            UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale?.Identifier.CultureInfo
            ?? System.Globalization.CultureInfo.InvariantCulture;

        private static LocalizedString WithArgument(LocalizedString s, object argument) =>
            new LocalizedString(s.TableReference, s.TableEntryReference) { Arguments = new[] { argument } };

        // HTML: hint da medição, "1/2 · Largura: prenda a ponta da fita no canto".
        private string MeasureHint(bool auto)
        {
            var m = Measuring;
            if (m.Done) return Text(_measureDoneHint);
            if (auto) return Text(_measureAutoHint);
            var kind = (int)m.Current.Kind;
            var hints = m.Attached ? _measurePullHints : _measureAttachHints;
            var text = kind < hints.Length ? Text(hints[kind]) : "";
            return $"{m.Step + 1}/{m.Dimensions.Count} \u00B7 {Text(_measureNames[kind])}: {text}";
        }

        private void ActOnMeasure(Hotspot h)
        {
            var m = Measuring;
            if (m == null || MeasureView == null) return;
            if (h == MeasureView.KeepSpot) KeepMeasures();
            else if (h == MeasureView.AutoSpot) MeasureByTheHouse();
            else if (h == MeasureView.TapeSpot && !m.Attached)
            {
                // HTML: prender → n.GWpreso, Oe.caption("").
                m.Attach();
                CloseMeasureCaption();
                SyncMeasure();
            }
        }

        // HTML: GWrel e GWres.
        private void OnMeasureReleased(MeasureResult r)
        {
            SyncMeasure();
            switch (r.Outcome)
            {
                case MeasureOutcome.HoldAndPull:
                    ShowMeasureCaption(_measureHoldAndPull, false);
                    break;
                case MeasureOutcome.PullFurther:
                    ShowMeasureCaption(Measuring.Current.Kind == DimensionKind.Spring ? _measurePullToSpring : _measurePullFurther, false);
                    break;
                default:
                    if (r.Grade == MeasureGrade.Far) ShowMeasureCaption(r.Short ? _measureShort : _measurePast, false);
                    else
                        ShowMeasureCaption(r.Grade == MeasureGrade.Exact ? _measureExact
                            : r.Grade == MeasureGrade.Good ? _measureGood : _measureFair, true);
                    break;
            }
        }

        // HTML: n.tA, "Anotar as medidas (a casa faz)", sem a corrida do instrumento (decisão 6).
        private void MeasureByTheHouse()
        {
            _measureAutoAt = double.PositiveInfinity;
            Measuring.MeasureAll();
            SyncMeasure();
            ShowMeasureCaption(WithArgument(_measureNoted, SizeText(WindowSize.Of(OrderShape()))), false);
        }

        // HTML: "Guardar a ficha" → St.go("frente", { from: "porta" }).
        private void KeepMeasures()
        {
            // O bilhete da Ada sobre "A casa faz" (B16) vem com a tela dele, como na visita.
            if (!Measuring.Finish(out _)) return;
            CloseMeasureCaption();
            MeasureView.Hide();
            Navigation.Enter(RoomIds.Shop);
            var door = _house.Current != null ? _house.Current.Station("porta") : null;
            if (door != null) _input.Focus(door);
        }

        private void ShowMeasureCaption(LocalizedString body, bool brief)
        {
            var now = Time.realtimeSinceStartupAsDouble;
            _measureCaption = new ReadingText { Kind = ReadingKind.Caption, Modal = false, Body = body };
            _measureCaptionUntil = brief ? now + MeasureCaptionSeconds : double.PositiveInfinity;
            Reading.Open(_measureCaption, now);
        }

        private void CloseMeasureCaption()
        {
            if (_measureCaption != null && Reading.Active == _measureCaption) Reading.Close(Time.realtimeSinceStartupAsDouble);
            _measureCaption = null;
            _measureCaptionUntil = double.PositiveInfinity;
        }

        private void UpdateMeasure()
        {
            if (Navigation == null || Navigation.Screen != ScreenIds.Measure) return;
            var now = Time.realtimeSinceStartupAsDouble;
            if (now >= _measureCaptionUntil) CloseMeasureCaption();
            if (now >= _measureAutoAt && Owner.Top == null) MeasureByTheHouse();
        }
    }
}
