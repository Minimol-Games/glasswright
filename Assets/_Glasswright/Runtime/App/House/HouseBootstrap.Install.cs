using System;
using System.Collections.Generic;
using Glasswright.Bench.Rendering;
using Glasswright.Core.House;
using Glasswright.Framework.Picking;
using Glasswright.Framework.Reading;
using Glasswright.House;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // C10 · instalar o vitral no cômodo do cliente (HTML: ln("instal"); as regras em InstallSession no Core). Por ora, a
    // chegada e os painéis no vão; a massa, o pano e a entrega vêm nas próximas fatias.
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

        /// <summary>A instalação aberta (null antes da primeira).</summary>
        internal InstallSession Installing { get; private set; }

        internal InstallView InstallView { get; private set; }

        // HTML: enter da instalação.
        private void EnterInstall(InstallView view, ClientVisitView rooms)
        {
            if (view.GetComponent<MeasureView>() is { } measure) measure.Hide();
            InstallView = view;
            var orderId = State.CurrentOrder;
            Installing = new InstallSession(State, _content, orderId);
            VisitRoom = rooms.Show(VisitSession.RoomOf(orderId));
            VisitRoom.CoverWindow();
            if (view.GetComponent<HouseScreen>() is { } screen)
            {
                screen.ApplyAmbient(InstallAmbient);
                if (VisitRoom.CameraAnchor != null) _house.CutScreenPerspective(VisitRoom.CameraAnchor, screen.FieldOfView);
            }
            var o = VisitRoom.WindowOrigin;
            view.Show(new InstallLayout(OrderShape(), new double2(o.x, o.y)), RenderInstallArt(), VisitRoom.WorkLightIntensity);
            _nextPanelAt = double.PositiveInfinity;
            _installAutoAt = Installing.HouseInstalls ? Time.realtimeSinceStartupAsDouble + InstallAutoDelay : double.PositiveInfinity;
            SyncInstall();
            var line = ArrivalLine(orderId);
            if (line != null)
                Reading.Open(new ReadingText { Kind = ReadingKind.Dialogue, Body = line, Last = true }, Time.realtimeSinceStartupAsDouble);
        }

        private LocalizedString ArrivalLine(string orderId)
        {
            foreach (var v in _installArrival)
                if (v != null && v.OrderId == orderId && v.Lines.Length > 0) return v.Lines[0];
            return null;
        }

        // HTML: GW.art(v), a arte acesa com k = min(1,6; 1000 / maior lado).
        private RenderTexture RenderInstallArt()
        {
            ReleaseInstallArt();
            if (_windowArtStyle == null || _stainedGlassCatalog == null) return null;
            _installArtRenderer ??= new WindowArtRenderer(_windowArtStyle);
            var glass = _stainedGlassCatalog.Get(_content.OrderStainedGlass(State.CurrentOrder).ToUpperInvariant());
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
            var spot = InstallView.PanelSpot;
            // Só o toque no primeiro painel: os outros sobem na sequência dele.
            var waiting = Installing.Step == InstallStep.Panels && Installing.PanelsPlaced == 0;
            if (waiting)
            {
                spot.SetVerb(Installing.HouseInstalls ? _installAllVerb : Installing.PanelCount > 1 ? _installPanelsVerb : _installPanelVerb);
                _input.SetHotspots(new List<Hotspot> { spot });
                _input.Focus(spot);
            }
            else _input.SetHotspots(Array.Empty<Hotspot>());
            _captions.ShowScreenHint(Installing.Step == InstallStep.Panels
                ? "1/3 \u00B7 " + Text(Installing.PanelCount > 1 ? _installPanelsHint : _installPanelHint)
                : "");
        }

        private void ActOnInstall(Hotspot h)
        {
            if (Installing == null || InstallView == null || h != InstallView.PanelSpot || Installing.PanelsPlaced > 0) return;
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
            for (var i = 0; i < Installing.PanelCount; i++) InstallView.Place(i);
            InstallView.SetWorkLight(1);
            SyncInstall();
            Reading.Open(new ReadingText { Kind = ReadingKind.Caption, Modal = false, Body = _installQuick }, Time.realtimeSinceStartupAsDouble);
        }

        private void UpdateInstall()
        {
            if (Navigation == null || Navigation.Screen != ScreenIds.Install)
            {
                if (InstallView == null || !InstallView.Shown) return;
                InstallView.Hide();
                ReleaseInstallArt();
                return;
            }
            var now = Time.realtimeSinceStartupAsDouble;
            if (now >= _nextPanelAt) PlaceNextPanel();
            if (now >= _installAutoAt && Owner.Top == null) ActOnInstall(InstallView.PanelSpot);
        }
    }
}
