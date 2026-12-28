using System;
using System.Collections.Generic;
using Glasswright.Bench.Rendering;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Characters;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Framework.Input;
using Glasswright.Framework.Picking;
using Glasswright.Framework.Reading;
using Glasswright.House;
using Glasswright.UI.Hud;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // C10 · instalar o vitral no cômodo do cliente (HTML: ln("instal"); as regras em InstallSession no Core). Por ora, a
    // chegada, os painéis no vão, a massa, o pano que cai e a entrega, com o cliente em cena.
    public sealed partial class HouseBootstrap
    {
        [Header("Instalação (C10)")]
        [Tooltip("As cores e os materiais da arte do vitral, os mesmos da bancada.")]
        [SerializeField] private WindowArtStyle _windowArtStyle;

        [Tooltip("A fala de cada cliente quando o vitral chega, uma por encomenda (HTML: VIS[eid].chega).")]
        [SerializeField] private VisitLines[] _installArrival = new VisitLines[0];

        [Tooltip("6abfb797: \"Encaixar os painéis\"")]
        [SerializeField] private LocalizedString _installPanelsVerb;

        [Tooltip("b17fa13b: \"Encaixar o painel\"")]
        [SerializeField] private LocalizedString _installPanelVerb;

        [Tooltip("52c06e25: \"Encaixar os painéis e firmar de uma vez\", com \"A casa faz\"")]
        [SerializeField] private LocalizedString _installAllVerb;

        [Tooltip("31a511f0: \"Encaixar os painéis, de baixo para cima\"")]
        [SerializeField] private LocalizedString _installPanelsHint;

        [Tooltip("58444d75: \"O painel inteiro: apoiar no peitoril\"")]
        [SerializeField] private LocalizedString _installPanelHint;

        [Tooltip("2d2e8cc4: \"O painel foi assentado no vão.\" (NV.ETAPA.inst)")]
        [SerializeField] private LocalizedString _installQuick;

        [Header("Massa (C10)")]
        [Tooltip("de9c500c: \"Massa no caixilho\"")]
        [SerializeField] private LocalizedString _puttyVerb;

        [Tooltip("3eee25cc: \"A casa passa a massa\"")]
        [SerializeField] private LocalizedString _puttyAutoVerb;

        [Tooltip("83be82a3: \"2/3 · Massa: corra a faca pelo caixilho, sem pressa · {0}%\"")]
        [SerializeField] private LocalizedString _puttyHint;

        [Tooltip("03ffb51e: \"Segure e corra a faca pela borda do vidro\", depois de um toque curto")]
        [SerializeField] private LocalizedString _puttyTapHint;

        [Tooltip("e6b367ec: \"A massa foi passada em volta do vidro.\" (NV.ETAPA.massa)")]
        [SerializeField] private LocalizedString _puttyQuick;

        [Tooltip("Os selos, na ordem de PuttyGrade: \"vedada\", 5834f72c \"bem vedada\" e c5090a42 \"massa de uma passada\"")]
        [SerializeField] private LocalizedString[] _puttySeals = new LocalizedString[3];

        [Header("Revelação e entrega (C10)")]
        [Tooltip("554de5d4: \"Descobrir a janela\"")]
        [SerializeField] private LocalizedString _uncoverVerb;

        [Tooltip("15bfec71: \"Ver o cartão\"")]
        [SerializeField] private LocalizedString _seeCardVerb;

        [Tooltip("A fala de cada cliente com a janela acesa: a da entrega e a de despedida (HTML: VIS[eid].fim e NV.FALAS.cli[eid]).")]
        [SerializeField] private VisitLines[] _deliveryLines = new VisitLines[0];

        [Tooltip("O comentário sobre o vidro limpo, leitoso ou batido (15542485, 59ad1ef1, fffe292e)")]
        [SerializeField] private LocalizedString[] _sheetRemarks = new LocalizedString[3];

        [Tooltip("53a5e96e: \"A janela está no lugar\"")]
        [SerializeField] private LocalizedString _deliveredTitle;

        [Tooltip("b8cb6f8b: \"Continuar\"")]
        [SerializeField] private LocalizedString _deliveredButton;

        // HTML: Bt(1.5, n.GWpanoCai) depois da massa e Bt(1.2, …) quando a casa instala.
        private const double ClothAfterPutty = 1.5;
        private const double ClothAfterHouse = 1.2;

        // HTML: Bt(6, GWshowCard), o respiro contra a luz, e Bt(1, Oe.say).
        private const double ContemplationSeconds = 6;
        private const double ClientSpeaksAfter = 1;

        [Header("Atalhos (C10)")]
        [Tooltip("S: pula os painéis e a massa no jeito Aconchego (HTML: GWinstalPular)")]
        [SerializeField] private InputActionReference _skip;

        [Tooltip("← e →: a hora do dia com a janela acesa (HTML: St.setHour)")]
        [SerializeField] private InputActionReference _previousHour;

        [SerializeField] private InputActionReference _nextHour;

        [Tooltip("c7284bd1: \"Pular\"")]
        [SerializeField] private LocalizedString _pillSkip;

        [Tooltip("78417146: \"Hora do dia\"")]
        [SerializeField] private LocalizedString _pillHour;

        private static readonly string[] KeySkip = { "S" };
        private static readonly string[] KeysHour = { "←", "→" };

        private enum InstallPill { None, Skip, Hour }

        // HTML: GWJUICE.seloTela, ms = 3400.
        private const float SealSeconds = 3.4f;

        // HTML: Bt(0.9, …), "A casa faz" começa sozinha.
        private const double InstallAutoDelay = 0.9;

        // HTML: os painéis entram em sequência com um gesto, Bt(0.15) e 0,75 s de subida cada.
        private const double NextPanelSeconds = 0.9;

        // HTML: REVEL-02 e o céu ambiente da visita, 1,25 contra 2,6.
        private const float InstallAmbient = 1.25f / 2.6f;

        private WindowArtRenderer _installArtRenderer;
        private RenderTexture _installArt;
        private double _installAutoAt = double.PositiveInfinity;
        private double _nextPanelAt = double.PositiveInfinity;
        private double _puttyAutoAt = double.PositiveInfinity;
        private double _clothFallsAt = double.PositiveInfinity;
        private double _cardAt = double.PositiveInfinity;
        private double _clientSpeaksAt = double.PositiveInfinity;
        private bool _hudHidden;
        private PuttyGesture _puttyGesture;
        private int _puttyPercent;

        /// <summary>A instalação aberta (null antes da primeira).</summary>
        internal InstallSession Installing { get; private set; }

        internal InstallView InstallView { get; private set; }

        // HTML: enter da instalação.
        private void EnterInstall(InstallView view, ClientVisitView rooms)
        {
            if (view.GetComponent<MeasureView>() is { } measure) measure.Hide();
            InstallView = view;
            var memory = _memoryOrder != null;
            var orderId = _memoryOrder ?? State.CurrentOrder;
            _memoryOrder = null;
            Installing = new InstallSession(State, _content, orderId, memory);
            VisitRoom = rooms.Show(VisitSession.RoomOf(orderId));
            VisitRoom.CoverWindow();
            if (view.GetComponent<HouseScreen>() is { } screen)
            {
                screen.ApplyAmbient(InstallAmbient * VisitRoom.AmbientBoost);
                if (VisitRoom.CameraAnchor != null) _house.CutScreenPerspective(VisitRoom.CameraAnchor, screen.FieldOfView);
            }
            var o = VisitRoom.WindowOrigin;
            var layout = new InstallLayout(_content.StainedGlassShape(_content.OrderStainedGlass(orderId)), new double2(o.x, o.y));
            var glass = OrderGlass(orderId);
            var outline = PuttyOutline.Of(glass.Silhouette, new double2(glass.Width, glass.Height), layout);
            view.Show(layout, RenderInstallArt(glass), outline, Installing.Bead, VisitRoom.WorkLightIntensity);
            _nextPanelAt = _puttyAutoAt = _clothFallsAt = _cardAt = _clientSpeaksAt = double.PositiveInfinity;
            _installAutoAt = Installing.HouseInstalls && !memory ? Time.realtimeSinceStartupAsDouble + InstallAutoDelay : double.PositiveInfinity;
            if (memory) ShowMemory();
            SyncInstall();
            var line = LineOf(memory ? _memoryLines : _installArrival, orderId);
            // HTML: Oe.portrait(visOf().pt) e Oe.say(…, "neutra").
            ShowClient(orderId, CharacterExpression.Neutral);
            if (line != null) SayInBalloon(line, CharacterExpression.Neutral, last: true);
        }

        private static LocalizedString LineOf(VisitLines[] lines, string orderId)
        {
            foreach (var v in lines)
                if (v != null && v.OrderId == orderId && v.Lines.Length > 0) return v.Lines[0];
            return null;
        }

        private StainedGlass OrderGlass(string orderId) =>
            _stainedGlassCatalog.Get(_content.OrderStainedGlass(orderId).ToUpperInvariant());

        // HTML: GW.art(v), a arte acesa com k = min(1,6; 1000 / maior lado).
        private RenderTexture RenderInstallArt(StainedGlass glass)
        {
            ReleaseInstallArt();
            if (_windowArtStyle == null) return null;
            _installArtRenderer ??= new WindowArtRenderer(_windowArtStyle);
            _installArt = _installArtRenderer.Render(glass, math.min(1.6, 1000 / math.max(glass.Width, glass.Height)), true);
            return _installArt;
        }

        private void ReleaseInstallArt()
        {
            if (_installArt == null) return;
            _installArt.Release();
            Destroy(_installArt);
            _installArt = null;
        }

        private void DisposeInstall()
        {
            ReleaseInstallArt();
            _installArtRenderer?.Dispose();
            _installArtRenderer = null;
        }

        // O que se clica e a dica do alto, pela etapa (HTML: on e hint).
        private void SyncInstall()
        {
            _puttyGesture = null;
            var putty = Installing.Step == InstallStep.Putty;
            InstallView.Bead.SetGapVisible(putty);
            InstallView.Knife.Hide();
            var spot = InstallView.PanelSpot;
            // Só o toque no primeiro painel: os outros sobem na sequência dele.
            var waiting = Installing.Step == InstallStep.Panels && Installing.PanelsPlaced == 0;
            if (waiting)
            {
                spot.SetVerb(Installing.HouseInstalls ? _installAllVerb : Installing.PanelCount > 1 ? _installPanelsVerb : _installPanelVerb);
                _input.SetHotspots(new List<Hotspot> { spot });
                _input.Focus(spot);
            }
            else if (putty) StartPutty();
            else if (Installing.Step == InstallStep.Cloth) Offer(InstallView.ClothSpot, _uncoverVerb);
            else if (Installing.Step == InstallStep.Done)
                Offer(InstallView.AnywhereSpot, Installing.IsMemory ? _memoryBackVerb : _dispatchedHome);
            else _input.SetHotspots(Array.Empty<Hotspot>());
            ShowInstallHint();
        }

        private void Offer(Hotspot spot, LocalizedString verb)
        {
            spot.SetVerb(verb);
            _input.SetHotspots(new List<Hotspot> { spot });
            _input.Focus(spot);
        }

        private void ShowInstallHint()
        {
            _puttyPercent = (int)math.floor(Installing.Bead.Coverage * 100 + 0.5);
            _captions.ShowScreenHint(Installing.Step switch
            {
                InstallStep.Panels => "1/3 \u00B7 " + Text(Installing.PanelCount > 1 ? _installPanelsHint : _installPanelHint),
                InstallStep.Putty => Format(_puttyHint, _puttyPercent),
                _ => "",
            });
        }

        // HTML: n.hM, ou "A casa passa a massa" com o ofício.
        private void StartPutty()
        {
            var spot = InstallView.PuttySpot;
            spot.SetVerb(Installing.HousePutties ? _puttyAutoVerb : _puttyVerb);
            _input.SetHotspots(new List<Hotspot> { spot });
            _input.Focus(spot);
            if (Installing.HousePutties)
            {
                _puttyAutoAt = Time.realtimeSinceStartupAsDouble + InstallAutoDelay;
                return;
            }
            _puttyGesture = new PuttyGesture(Installing, InstallView, OnPuttyLaid, ShowPuttyTapHint);
            _input.SetGesture(_puttyGesture);
        }

        private void ShowPuttyTapHint() => _captions.ShowScreenHint(Text(_puttyTapHint));

        // HTML: H.puttySync e n.GWmCov; com o bastante, n.GWmFim.
        private void OnPuttyLaid()
        {
            if (Installing.PuttyIsEnough)
            {
                FinishPutty();
                return;
            }
            InstallView.Bead.Refresh(Installing.Bead);
            ShowInstallHint();
        }

        // HTML: n.GWmFim, sem a onda e o brilho da massa que assenta (decisão 6).
        private void FinishPutty()
        {
            _puttyAutoAt = double.PositiveInfinity;
            var grade = Installing.FinishPutty();
            InstallView.Bead.Refresh(Installing.Bead);
            _clothFallsAt = Time.realtimeSinceStartupAsDouble + ClothAfterPutty;
            SyncInstall();
            if (grade is { } g) _captions.ShowSeal(Text(_puttySeals[(int)g]), SealSeconds);
        }

        private void PuttyByTheHouse()
        {
            if (!Installing.PuttyByTheHouse()) return;
            FinishPutty();
            Reading.Open(new ReadingText { Kind = ReadingKind.Caption, Modal = false, Body = _puttyQuick }, Time.realtimeSinceStartupAsDouble);
        }

        private void ActOnInstall(Hotspot h)
        {
            if (Installing == null || InstallView == null) return;
            if (h == InstallView.PuttySpot && Installing.Step == InstallStep.Putty)
            {
                if (Installing.HousePutties) PuttyByTheHouse();
                else if (_puttyGesture != null && !_puttyGesture.TouchedEdge) ShowPuttyTapHint();
                return;
            }
            if (h == InstallView.ClothSpot)
            {
                UncoverWindow();
                return;
            }
            if (h == InstallView.AnywhereSpot)
            {
                if (Installing.IsMemory) Navigation.OpenScreen(ScreenIds.Memories);
                else if (Installing.Step == InstallStep.Done) TurnDay(); // HTML: NV.goHomeNextDay
                else ShowDelivery();
                return;
            }
            if (h != InstallView.PanelSpot || Installing.PanelsPlaced > 0) return;
            _house.CutScreenPerspective(InstallView.CloseCamera, InstallView.CloseFieldOfView);
            if (Installing.HouseInstalls) InstallByTheHouse();
            else PlaceNextPanel();
        }

        // HTML: o tap de H.panels[t], que chama o do painel seguinte.
        private void PlaceNextPanel()
        {
            var index = Installing.PanelsPlaced;
            if (!Installing.PlacePanel()) return;
            InstallView.Place(index);
            var more = Installing.Step == InstallStep.Panels;
            _nextPanelAt = more ? Time.realtimeSinceStartupAsDouble + NextPanelSeconds : double.PositiveInfinity;
            if (!more) InstallView.SetWorkLight(1);
            SyncInstall();
        }

        // HTML: "Encaixar os painéis e firmar de uma vez", com NV.etapaDiz("inst").
        private void InstallByTheHouse()
        {
            _installAutoAt = double.PositiveInfinity;
            if (!Installing.FinishAll()) return;
            _clothFallsAt = Time.realtimeSinceStartupAsDouble + ClothAfterHouse;
            ShowInstalled();
            Reading.Open(new ReadingText { Kind = ReadingKind.Caption, Modal = false, Body = _installQuick }, Time.realtimeSinceStartupAsDouble);
        }

        // HTML: n.GWpanoCai → n.GWrevFim: a janela acesa, sem HUD nem cartão, e a encomenda entregue.
        private void UncoverWindow()
        {
            _clothFallsAt = double.PositiveInfinity;
            if (!Installing.Reveal()) return;
            var now = Time.realtimeSinceStartupAsDouble;
            if (Reading.Active != null) Reading.Close(now); // HTML: body.gwContempla esconde a legenda
            _captions.HideSeal();
            _characters.Hide(); // HTML: Oe.portrait(null), a janela sozinha
            if (Installing.AskForNote) LeaveCraftNote(CraftStage.Install);
            LightTheWindow();
            VisitRoom.ReactToTheLight();
            _house.CutScreenPerspective(InstallView.RevealCamera, (float)InstallLayout.RevealFieldOfView);
            SetInstallHud(false);
            _cardAt = now + ContemplationSeconds;
            _captions.ShowScreenHint("");
            Offer(InstallView.AnywhereSpot, _seeCardVerb);
        }

        private void LightTheWindow()
        {
            InstallView.Uncover(State.Hour);
            VisitRoom.SetFire(InstallView.Reveal.FireBrightness);
        }

        // HTML: pills(n); as da revelação somem com o HUD na contemplação.
        private InstallPill CurrentInstallPill()
        {
            if (Navigation.Screen != ScreenIds.Install || Installing == null || _hudHidden) return InstallPill.None;
            return Installing.CanSkip ? InstallPill.Skip
                : Installing.Step >= InstallStep.Revealed ? InstallPill.Hour : InstallPill.None;
        }

        private bool AddInstallPill(List<HudPill> pills, InstallPill pill)
        {
            if (pill == InstallPill.Skip) pills.Add(new HudPill(KeySkip, Text(_pillSkip), SkipInstall));
            else if (pill == InstallPill.Hour) pills.Add(new HudPill(KeysHour, Text(_pillHour), null));
            return pill != InstallPill.None;
        }

        // HTML: key(n, e) da instalação.
        private void UpdateInstallKeys()
        {
            if (Installing == null) return;
            if (Pressed(_skip)) SkipInstall();
            else if (Installing.Step >= InstallStep.Revealed)
            {
                var step = Pressed(_previousHour) ? -1 : Pressed(_nextHour) ? 1 : 0;
                if (step == 0) return;
                State.Hour = HouseHour.Wrap(State.Hour + step);
                _house.SetHour(State.Hour);
                LightTheWindow();
                _characters.SetHour(_house.Hour);
            }
        }

        // HTML: RITMO-06, "Pular" leva direto ao pano, que espera o clique.
        private void SkipInstall()
        {
            if (Owner.Top != null || !Installing.CanSkip || !Installing.FinishAll()) return;
            _nextPanelAt = _puttyAutoAt = _installAutoAt = double.PositiveInfinity;
            ShowInstalled();
        }

        // Os painéis no vão, a massa pronta e a câmera de perto.
        private void ShowInstalled()
        {
            _house.CutScreenPerspective(InstallView.CloseCamera, InstallView.CloseFieldOfView);
            for (var i = 0; i < Installing.PanelCount; i++) InstallView.Place(i);
            InstallView.SetWorkLight(1);
            InstallView.Bead.Refresh(Installing.Bead);
            SyncInstall();
        }

        private void SetInstallHud(bool on)
        {
            _hudHidden = !on;
            _captions.SetVisible(on);
            if (_status != null) _status.SetVisible(on);
        }

        // HTML: GWshowCard, o cliente volta surpreso, 1 s calado, e então sorri e fala.
        private void ShowDelivery()
        {
            if (double.IsPositiveInfinity(_cardAt)) return;
            _cardAt = double.PositiveInfinity;
            SetInstallHud(true);
            _input.SetHotspots(Array.Empty<Hotspot>());
            ShowClient(Installing.OrderId, CharacterExpression.Surprised);
            // HTML: GWBinst.retrato(…, !0), a cor do vitral aos pés do cliente.
            if (_installArt != null) _characters.SetFloorLight(WindowArtSampler.LightOf(_installArt));
            _clientSpeaksAt = Time.realtimeSinceStartupAsDouble + ClientSpeaksAfter;
        }

        // HTML: Oe.say(GW10folhaFala(fim, eid)) → Oe.say(NV.FALAS.cli[eid]) → o cartão.
        private void SayDelivery(int line)
        {
            var session = Installing;
            var lines = Array.Find(_deliveryLines, v => v != null && v.OrderId == session.OrderId)?.Lines;
            if (lines == null || line >= lines.Length)
            {
                ShowDeliveryCard();
                return;
            }
            var body = lines[line];
            if (line == 0 && State.BenchOrders.TryGetValue(session.OrderId, out var record) && SheetRemark.For(record.Sheets) is { } sheet)
                body = new LocalizedString(_plainText.TableReference, _plainText.TableEntryReference)
                {
                    Arguments = new object[] { Text(lines[0]) + " " + Text(_sheetRemarks[sheet]) },
                };
            SayInBalloon(body, CharacterExpression.Smile, line == lines.Length - 1, () =>
            {
                if (Installing == session && Navigation.Screen == ScreenIds.Install) SayDelivery(line + 1);
            });
        }

        // HTML: Oe.banner(53a5e96e, GWentregaCorpo(res, eid), b8cb6f8b, …, "sideL") e, ao fechar, n.step = 99.
        private void ShowDeliveryCard()
        {
            if (_banner == null)
            {
                CloseDeliveryCard();
                return;
            }
            _bannerLayer ??= Owner.Open(InputLayer.Banner);
            _banner.ShowCard(Text(_deliveredTitle), DeliveryLines(Installing.OrderId), Text(_deliveredButton), CloseDeliveryCard);
        }

        // HTML: tv → Oe.clear(), n.step = 99 e NV.goHomeNextDay().
        private void GoHomeFromInstall()
        {
            if (Reading.Active != null) Reading.Close(Time.realtimeSinceStartupAsDouble);
            Installing.CloseCard();
            _cardAt = _clientSpeaksAt = double.PositiveInfinity;
            SetInstallHud(true);
            TurnDay();
        }

        private void CloseDeliveryCard()
        {
            _bannerLayer?.Dispose();
            _bannerLayer = null;
            Installing.CloseCard();
            SyncInstall();
        }

        private void UpdateInstall()
        {
            if (Navigation == null || Navigation.Screen != ScreenIds.Install)
            {
                if (InstallView == null || !InstallView.Shown) return;
                InstallView.Hide();
                if (_hudHidden) SetInstallHud(true);
                _captions.HideSeal();
                ReleaseInstallArt();
                return;
            }
            var now = Time.realtimeSinceStartupAsDouble;
            if (now >= _nextPanelAt) PlaceNextPanel();
            if (now >= _puttyAutoAt && Owner.Top == null) PuttyByTheHouse();
            if (now >= _clothFallsAt && Owner.Top == null) UncoverWindow();
            if (now >= _cardAt) ShowDelivery();
            if (now >= _clientSpeaksAt)
            {
                _clientSpeaksAt = double.PositiveInfinity;
                SayDelivery(0);
            }
            if (now >= _installAutoAt && Owner.Top == null) ActOnInstall(InstallView.PanelSpot);
        }
    }
}
