using System.Collections.Generic;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Windows;
using Glasswright.Framework.Picking;
using Glasswright.Framework.Reading;
using Glasswright.House;
using Glasswright.UI.House;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // C09 · medir a janela do cliente com a fita, a régua e o compasso: prender, puxar, soltar e ler, uma cota por vez, e
    // guardar a ficha (HTML: ln("medicao"); as regras em MeasureSession no Core).
    public sealed partial class HouseBootstrap
    {
        [Header("Medir a janela (C09)")]
        [Tooltip("A lupa à esquerda, com a leitura de perto (HTML: #lupa).")]
        [SerializeField] private MeasureLensView _measureLens;

        [Tooltip("A ficha à direita, com o croqui e o carimbo (HTML: #ficha).")]
        [SerializeField] private MeasureCardView _measureCard;

        [Tooltip("O nome de cada cota, na ordem do DimensionKind: largura, altura, nascente, flecha, raio (NV.cotas, nome).")]
        [SerializeField] private LocalizedString[] _measureNames = new LocalizedString[5];

        [Tooltip("A dica de prender o instrumento, por cota: largura, altura, nascente, flecha, raio (310c5301, 896efd29, b6b61175, 4117450f, 6c7655de).")]
        [SerializeField] private LocalizedString[] _measureAttachHints = new LocalizedString[5];

        [Tooltip("A dica de puxar, por cota (c6cf58b9, 4450acf9, 64131c92, 07fccd26, bec3a898).")]
        [SerializeField] private LocalizedString[] _measurePullHints = new LocalizedString[5];

        [Tooltip("eb6680b0: \"Medidas tiradas\"")]
        [SerializeField] private LocalizedString _measureDoneHint;

        [Tooltip("809a870c: \"A casa mede por você (Opções › Jogabilidade)\"")]
        [SerializeField] private LocalizedString _measureAutoHint;

        [Tooltip("0f98fde4: \"Prender a ponta da fita\"")]
        [SerializeField] private LocalizedString _measureAttachVerb;

        [Tooltip("91ea5100: \"Medir: {0}\"")]
        [SerializeField] private LocalizedString _measurePullVerb;

        [Tooltip("0caa7736: \"Prender o pé da régua na corda\"")]
        [SerializeField] private LocalizedString _measureAttachRuleVerb;

        [Tooltip("6c3cfb37: \"Medir a flecha\"")]
        [SerializeField] private LocalizedString _measureRiseVerb;

        [Tooltip("d95612dc: \"Pousar a ponta seca na corda\"")]
        [SerializeField] private LocalizedString _measureAttachCompassVerb;

        [Tooltip("4440e3a4: \"Medir o raio\"")]
        [SerializeField] private LocalizedString _measureRadiusVerb;

        [Tooltip("f2f48a04: \"Segure e arraste a régua para cima.\"")]
        [SerializeField] private LocalizedString _measureHoldRule;

        [Tooltip("650cec95: \"Segure a ponta seca e corra pela corda.\"")]
        [SerializeField] private LocalizedString _measureHoldCompass;

        [Tooltip("63cc2171: \"Desdobre a régua até o vértice do arco e solte ali.\"")]
        [SerializeField] private LocalizedString _measurePullToTop;

        [Tooltip("28ba22ad: \"O giz ficou curto. Corra a ponta seca de novo, sem pressa.\"")]
        [SerializeField] private LocalizedString _measureChalkShort;

        [Tooltip("f417001a: \"O giz passou da pedra. Corra a ponta seca de novo, sem pressa.\"")]
        [SerializeField] private LocalizedString _measureChalkPast;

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

        // HTML: Bt(0.55, …), o número lido fica a lápis antes de o certo entrar a tinta.
        private const double MeasurePencilSeconds = 0.55;

        private double _measureInkAt = double.PositiveInfinity;
        private DimensionKind _measureInkKind;
        private MeasureGrade _measureInkGrade;
        private double _measureAutoAt = double.PositiveInfinity;
        private double _measureCaptionUntil = double.PositiveInfinity;
        private ReadingText _measureCaption;

        /// <summary>A medição aberta (null antes da primeira).</summary>
        internal MeasureSession Measuring { get; private set; }

        // HTML: só a visita multiplica a hemisférica por 2,6.
        private const float MeasureAmbient = 1 / 2.6f;

        internal MeasureView MeasureView { get; private set; }

        private bool MeasureAuto => CraftFlow.IsAuto(State, CraftStage.Measure);

        private WindowShape OrderShape() => _content.StainedGlassShape(_content.OrderStainedGlass(State.CurrentOrder));

        private bool CanMeasureWindow() => VisitView != null && VisitView.GetComponent<MeasureView>() != null;

        // HTML: enter da medição.
        private void EnterMeasure(MeasureView view)
        {
            MeasureView = view;
            var shape = OrderShape();
            Measuring = new MeasureSession(State, shape);
            var o = VisitRoom.WindowOrigin;
            view.Show(new MeasureLayout(shape, new double2(o.x, o.y)), VisitRoom.WorkLightIntensity);
            view.GetComponent<HouseScreen>()?.ApplyAmbient(MeasureAmbient * VisitRoom.AmbientBoost);
            _house.CutScreenPerspective(view.CameraAnchor, view.FieldOfView);
            CloseMeasureCaption();
            _measureAutoAt = MeasureAuto ? Time.realtimeSinceStartupAsDouble + MeasureAutoDelay : double.PositiveInfinity;
            _measureInkAt = double.PositiveInfinity;
            if (_measureCard != null)
                _measureCard.Open(Measuring, shape, new DimensionSketch(shape, OrderSilhouette()), PlaceName(State.CurrentOrder), MeasureKeepGlyph());
            SyncMeasure();
        }

        private IReadOnlyList<double2> OrderSilhouette() => _stainedGlassCatalog == null
            ? null
            : _stainedGlassCatalog.Get(_content.OrderStainedGlass(State.CurrentOrder).ToUpperInvariant()).Silhouette;

        private string MeasureKeepGlyph() => GlyphA();

        // HTML: GWres. A leitura justa entra direto a tinta; a boa e a aceita passam pelo lápis.
        private void WriteOnMeasureCard(DimensionKind kind, MeasureResult r)
        {
            if (_measureCard == null || r.Outcome != MeasureOutcome.Read || r.Grade == MeasureGrade.Far) return;
            _measureInkAt = double.PositiveInfinity;
            _measureCard.Refresh(MeasureKeepGlyph());
            if (r.Grade == MeasureGrade.Exact)
            {
                _measureCard.ShowSeal(kind, r.Grade);
                return;
            }
            _measureCard.ShowPencil(kind, r.Reading);
            _measureInkAt = Time.realtimeSinceStartupAsDouble + MeasurePencilSeconds;
            _measureInkKind = kind;
            _measureInkGrade = r.Grade;
        }

        /// <summary>Põe a cena como a sessão diz: o instrumento, o que se clica, o gesto e a dica (HTML: n.place, hint).</summary>
        private void SyncMeasure()
        {
            var m = Measuring;
            var view = MeasureView;
            var auto = MeasureAuto && m.Step == 0;
            var instrument = view.Spot(m.Current.Tool);
            var target = m.Done ? view.KeepSpot : auto ? view.AutoSpot : instrument;
            view.KeepSpot.gameObject.SetActive(m.Done);
            view.AutoSpot.gameObject.SetActive(!m.Done && auto);
            PlaceInstrument(0);
            if (target == instrument) target.SetVerb(MeasureVerb());
            _input.SetHotspots(new List<Hotspot> { target });
            if (target == instrument && m.Attached) _input.SetGesture(new MeasureGesture(m, view, PlaceInstrument, OnMeasureReleased));
            _input.Focus(target);
            _captions.ShowScreenHint(MeasureHint(auto));
        }

        // HTML: vis e lupa, a cada movimento da mão.
        private void PlaceInstrument(double tilt)
        {
            MeasureView.SetInstrument(Measuring, tilt);
            if (_measureLens != null) _measureLens.Show(LensReading.Of(Measuring));
        }

        // HTML: os verbos de prender e medir, por instrumento.
        private LocalizedString MeasureVerb()
        {
            var m = Measuring;
            switch (m.Current.Tool)
            {
                case MeasuringTool.FoldingRule:
                    return m.Attached ? _measureRiseVerb : _measureAttachRuleVerb;
                case MeasuringTool.BeamCompass:
                    return m.Attached ? _measureRadiusVerb : _measureAttachCompassVerb;
                default:
                    return m.Attached
                        ? WithArgument(_measurePullVerb, Text(_measureNames[(int)m.Current.Kind]).ToLower(CurrentCulture()))
                        : _measureAttachVerb;
            }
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
            return $"{m.Step + 1}/{m.Dimensions.Count} \u00B7 {Text(_measureNames[kind])}: {Text(hints[kind])}";
        }

        private void ActOnMeasure(Hotspot h)
        {
            var m = Measuring;
            if (m == null || MeasureView == null) return;
            if (h == MeasureView.KeepSpot) KeepMeasures();
            else if (h == MeasureView.AutoSpot) MeasureByTheHouse();
            else if (!m.Done && h == MeasureView.Spot(m.Current.Tool) && !m.Attached)
            {
                // HTML: prender → n.GWpreso, Oe.caption("").
                m.Attach();
                CloseMeasureCaption();
                SyncMeasure();
            }
        }

        // HTML: GWrel e GWres.
        internal void OnMeasureReleased(MeasureResult r)
        {
            // A leitura "longe" e as dicas ficam na mesma cota: o instrumento é o que se soltou.
            // A leitura que valeu é a da cota anterior, porque a sessão já passou à próxima.
            if (r.Outcome == MeasureOutcome.Read && r.Grade != MeasureGrade.Far)
                WriteOnMeasureCard(Measuring.Dimensions[Measuring.Step - 1].Kind, r);
            var tool = Measuring.Current.Tool;
            SyncMeasure();
            switch (r.Outcome)
            {
                case MeasureOutcome.HoldAndPull:
                    ShowMeasureCaption(tool == MeasuringTool.FoldingRule ? _measureHoldRule
                        : tool == MeasuringTool.BeamCompass ? _measureHoldCompass : _measureHoldAndPull, false);
                    break;
                case MeasureOutcome.PullFurther:
                    ShowMeasureCaption(Measuring.Current.Kind == DimensionKind.Spring ? _measurePullToSpring
                        : Measuring.Current.Kind == DimensionKind.Rise ? _measurePullToTop : _measurePullFurther, false);
                    break;
                default:
                    if (r.Grade == MeasureGrade.Far && tool == MeasuringTool.BeamCompass)
                        ShowMeasureCaption(r.Short ? _measureChalkShort : _measureChalkPast, false);
                    else if (r.Grade == MeasureGrade.Far) ShowMeasureCaption(r.Short ? _measureShort : _measurePast, false);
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
            if (_measureCard != null) _measureCard.Refresh(MeasureKeepGlyph());
            SyncMeasure();
            ShowMeasureCaption(WithArgument(_measureNoted, SizeText(WindowSize.Of(OrderShape()))), false);
        }

        // HTML: "Guardar a ficha" → St.go("frente", { from: "porta" }).
        private void KeepMeasures()
        {
            if (!Measuring.Finish(out var craftNote)) return;
            if (craftNote) LeaveCraftNote(CraftStage.Measure);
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
            if (Navigation == null || Navigation.Screen != ScreenIds.Measure)
            {
                if (_measureLens != null && _measureLens.Shown) _measureLens.Hide();
                if (_measureCard != null && _measureCard.Shown) _measureCard.Hide();
                return;
            }
            var now = Time.realtimeSinceStartupAsDouble;
            if (now >= _measureCaptionUntil) CloseMeasureCaption();
            if (now >= _measureInkAt)
            {
                _measureInkAt = double.PositiveInfinity;
                _measureCard.Refresh(MeasureKeepGlyph());
                _measureCard.ShowSeal(_measureInkKind, _measureInkGrade);
            }
            if (now >= _measureAutoAt && Owner.Top == null) MeasureByTheHouse();
        }
    }
}
