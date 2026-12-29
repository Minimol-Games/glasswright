using System;
using System.Collections.Generic;
using Glasswright.Bench.Rendering;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Framework.Picking;
using Glasswright.House;
using Glasswright.UI.House;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // C16 · a parede de memórias: as fotos sépia reabrem a janela em cor, e as cartas são relidas (HTML: ln("memorias")).
    public sealed partial class HouseBootstrap
    {
        [Header("Parede de memórias (C16)")]
        [Tooltip("aa94ae4e: \"Lembrar em cor\"")]
        [SerializeField] private LocalizedString _memoryPhotoVerb;

        [Tooltip("ce719c84: \"Ler a carta\"")]
        [SerializeField] private LocalizedString _memoryLetterVerb;

        [Tooltip("f8529e0d: \"Voltar às memórias\"")]
        [SerializeField] private LocalizedString _memoryBackVerb;

        [Tooltip("be4fed0a: \"{0} · abril de 1907\"")]
        [SerializeField] private LocalizedString _memoryPhotoCaption;

        [Tooltip("efc76b10: \"ainda por chegar\"")]
        [SerializeField] private LocalizedString _memoryToCome;

        [Tooltip("d1a201a6: \"{0} · ainda por chegar\"")]
        [SerializeField] private LocalizedString _memoryPlaceToCome;

        [Tooltip("be946fce: \"A foto é sépia · a lembrança tem cor\"")]
        [SerializeField] private LocalizedString _memoryHint;

        [Tooltip("9c24923b: \"Parede vazia, por enquanto · …\"")]
        [SerializeField] private LocalizedString _memoryEmptyHint;

        [Tooltip("d7a99340: \"Ver a placa Autochrome contra a luz\"")]
        [SerializeField] private LocalizedString _plateVerb;

        [Tooltip("a5b764c6: \"Voltar à parede\"")]
        [SerializeField] private LocalizedString _plateBackVerb;

        [Tooltip("23313e81: a legenda da placa Autochrome.")]
        [SerializeField] private LocalizedString _plateCaption;

        [Tooltip("09d81c85: \"A única fotografia em cor da casa\"")]
        [SerializeField] private LocalizedString _plateHint;

        [Tooltip("69b0b06e com 37aeed58: \"{0} · abril de 1907. A foto é sépia; a lembrança tem cor.\"")]
        [SerializeField] private LocalizedString _memoryFromMap;

        [Tooltip("A fala do cliente ao reabrir a janela (HTML: VIS[eid].mem).")]
        [SerializeField] private VisitLines[] _memoryLines = new VisitLines[0];

        [Tooltip("Passa a arte do vitral para sépia (HTML: o filter do memPhoto).")]
        [SerializeField] private Material _sepiaPhoto;

        // O lado maior da arte na foto, em pixels: a foto tem no máximo 187 × 157 px de janela, vista a 1,5×.
        private const double PhotoArtSide = 512;

        // HTML: setTimeout 900 no mapa e 2600 na parede.
        private const float WallAfterMapDelay = 0.9f;
        private const float WallStepBackDelay = 2.6f;

        private readonly Dictionary<string, RenderTexture> _photoArt = new Dictionary<string, RenderTexture>();
        private readonly Dictionary<string, RenderTexture> _pictureArt = new Dictionary<string, RenderTexture>();

        // A encomenda da memória que a próxima instalação abre (HTML: St.go("instal", { memoria: true })).
        private string _memoryOrder;

        // A foto em que a parede abre, vindo do mapa (HTML: cr.memorias.focusEid).
        private string _wallFocus;

        // Conta as entradas na parede: um recuo atrasado de uma visita anterior não vale.
        private int _wallVisit;
        private bool _plateZoomed;

        internal MemoryWallPaperView WallPapers { get; private set; }

        internal MemoryWallView Wall { get; private set; }

        // HTML: enter e n.refresh.
        private void EnterMemories(MemoryWallPaperView view, MemoryWallView wall)
        {
            WallPapers = view;
            Wall = wall;
            _wallVisit++;
            wall.SetHour(HouseHour.Wrap(State.Hour));
            var spots = _house.CurrentScreen.Hotspots;
            for (var k = 0; k < MemoryWall.SlotCount; k++)
            {
                var item = MemoryWall.ItemAt(State, k);
                if (item == null)
                {
                    var expected = MemoryWall.ExpectedOrder(State, _content, k);
                    view.ShowEmpty(k, expected != null ? Format(_memoryPlaceToCome, WallPlace(expected)) : Text(_memoryToCome));
                    continue;
                }
                if (item.IsPhoto)
                    view.ShowPhoto(k, VisitSession.RoomOf(item.OrderId), PhotoArt(item.OrderId), Format(_memoryPhotoCaption, WallPlace(item.OrderId)));
                else
                {
                    var t = Array.Find(_thanksLetters, x => x.OrderId == item.OrderId);
                    view.ShowLetter(k, PlaceOf(item.OrderId), Text(t.Body), Text(t.Signature), t.Paper);
                }
                spots[k].SetVerb(item.IsPhoto ? _memoryPhotoVerb : _memoryLetterVerb);
            }
            wall.PlateSpot.SetVerb(_plateVerb);
            wall.AnywhereSpot.SetVerb(_plateBackVerb);
            var photo = _wallFocus != null ? MemoryWall.PhotoSlotOf(State, _wallFocus) : -1;
            ShowWall(photo >= 0 ? photo : MemoryWall.LatestSlot(State));
            if (photo >= 0)
            {
                _house.CutScreenPerspective(wall.PhotoCamera(photo), _house.CurrentScreen.FieldOfView);
                ShowPlain(Format(_memoryFromMap, WallPlace(_wallFocus)));
                _ = StepBackLater(_wallVisit);
            }
            _wallFocus = null;
        }

        // A parede inteira: os papéis e a placa respondem.
        private void ShowWall(int focus)
        {
            _plateZoomed = false;
            var spots = _house.CurrentScreen.Hotspots;
            var shown = new List<Hotspot>();
            for (var k = 0; k < MemoryWall.SlotCount; k++)
                if (MemoryWall.ItemAt(State, k) != null) shown.Add(spots[k]);
            shown.Add(Wall.PlateSpot);
            _input.SetHotspots(shown);
            _input.Focus(focus >= 0 ? spots[focus] : Wall.PlateSpot); // HTML: Qn, a tela nunca fica sem foco
            _captions.ShowScreenHint(Text(State.Wall.Count > 0 ? _memoryHint : _memoryEmptyHint));
        }

        // HTML: o tap da placa (n.zoomed = true) e o "Voltar à parede".
        private void ZoomPlate(bool zoomed)
        {
            var screen = _house.CurrentScreen;
            if (!zoomed)
            {
                if (Reading.Active != null) Reading.Close(Time.realtimeSinceStartupAsDouble);
                _house.CutScreenPerspective(screen.CameraAnchor, screen.FieldOfView);
                ShowWall(-1);
                _input.Focus(Wall.PlateSpot);
                return;
            }
            _plateZoomed = true;
            _house.CutScreenPerspective(Wall.PlateCamera, screen.FieldOfView);
            _input.SetHotspots(new List<Hotspot> { Wall.AnywhereSpot });
            _input.Focus(Wall.AnywhereSpot);
            _captions.ShowScreenHint(Text(_plateHint));
            ShowPlain(Text(_plateCaption));
        }

        // HTML: o tap do alfinete entregue, 0,9 s depois da legenda.
        private async Awaitable OpenWallLater(string orderId)
        {
            var map = MapView;
            try
            {
                await Awaitable.WaitForSecondsAsync(WallAfterMapDelay, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            if (Navigation.Screen != ScreenIds.Map || MapView != map) return;
            _wallFocus = orderId;
            Navigation.OpenScreen(ScreenIds.Memories);
        }

        // HTML: n.focusT, a câmera recua da foto para a parede inteira.
        private async Awaitable StepBackLater(int visit)
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(WallStepBackDelay, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            if (Navigation.Screen != ScreenIds.Memories || visit != _wallVisit || _plateZoomed) return;
            _house.CutScreenPerspective(_house.CurrentScreen.CameraAnchor, _house.CurrentScreen.FieldOfView);
        }

        // HTML: NV.lugar(eid), o nome do lugar na cidade ou a cidade da carta.
        private string WallPlace(string orderId) => _content.IsCityOrder(orderId) ? PlaceName(orderId) : PlaceOf(orderId);

        // HTML: o tap de cada vaga.
        private void ActOnMemories(Hotspot h)
        {
            if (h == Wall.PlateSpot || h == Wall.AnywhereSpot)
            {
                ZoomPlate(h == Wall.PlateSpot);
                return;
            }
            var spots = _house.CurrentScreen.Hotspots;
            for (var k = 0; k < MemoryWall.SlotCount; k++)
            {
                if (spots[k] != h || MemoryWall.ItemAt(State, k) is not { } item) continue;
                if (item.IsPhoto) OpenMemory(item.OrderId);
                else
                {
                    var t = Array.Find(_thanksLetters, x => x.OrderId == item.OrderId);
                    ShowPlain("<i>\u201C" + Text(t.Body) + "\u201D</i> \u2014 " + Text(t.Signature));
                }
                return;
            }
        }

        // HTML: NV.memory(eid) → St.go("instal", { memoria: true }).
        private void OpenMemory(string orderId)
        {
            _memoryOrder = orderId;
            Navigation.OpenScreen(ScreenIds.Install, ScreenIds.Memories);
        }

        // HTML: enter da instalação com n.mem: os painéis no vão, a janela já acesa e a fala da lembrança.
        private void ShowMemory()
        {
            for (var i = 0; i < Installing.PanelCount; i++) InstallView.Place(i);
            LightTheWindow();
            VisitRoom.ReactToTheLight();
            _house.CutScreenPerspective(InstallView.RevealCamera, (float)InstallLayout.RevealFieldOfView);
        }

        // HTML: memPhoto, GW.art(v) com o filter de foto antiga.
        private RenderTexture PhotoArt(string orderId)
        {
            if (_sepiaPhoto == null) return null;
            return ArtOf(_content.OrderStainedGlass(orderId), _photoArt, _sepiaPhoto);
        }

        // E07 · a miniatura do vitral entregue no caderno, nas cores dele (HTML: SCR.cad mini, pintaMini).
        private RenderTexture WindowPicture(string orderId) => GlassPicture(_content.OrderStainedGlass(orderId));

        // E06 · a de uma prancha da estante, com ou sem encomenda (HTML: SCR.pran pinta).
        private RenderTexture GlassPicture(string stainedGlass) => ArtOf(stainedGlass, _pictureArt, null);

        // Os painéis do pátio decodificam o sRGB no shader (WindowPanel), então a textura deles guarda os bytes crus.
        private RenderTexture ArtOf(string stainedGlass, Dictionary<string, RenderTexture> made, Material filter, bool forPanels = false)
        {
            if (made.TryGetValue(stainedGlass, out var done)) return done;
            if (_windowArtStyle == null) return null;
            var glass = _stainedGlassCatalog.Get(stainedGlass.ToUpperInvariant());
            _installArtRenderer ??= new WindowArtRenderer(_windowArtStyle);
            var art = _installArtRenderer.Render(glass, PhotoArtSide / math.max(glass.Width, glass.Height), true);
            var photo = new RenderTexture(art.width, art.height,
                forPanels ? GraphicsFormat.R8G8B8A8_UNorm : GraphicsFormat.R8G8B8A8_SRGB, GraphicsFormat.None)
            {
                name = (filter != null ? "MemoryPhoto_" : "WindowPicture_") + stainedGlass,
                useMipMap = true,
                autoGenerateMips = false,
                filterMode = FilterMode.Trilinear,
            };
            // A arte já vem em sRGB num alvo UNorm: sem filtro, os bytes passam como estão, sem codificar de novo.
            if (filter != null) Graphics.Blit(art, photo, filter);
            else Graphics.CopyTexture(art, 0, 0, photo, 0, 0);
            photo.GenerateMips();
            art.Release();
            Destroy(art);
            made[stainedGlass] = photo;
            return photo;
        }

        private void DisposeMemories()
        {
            foreach (var made in new[] { _photoArt, _pictureArt, _sealArt, _drawingArt, _panelArt, _cartoonArt })
            {
                foreach (var photo in made.Values)
                {
                    photo.Release();
                    Destroy(photo);
                }
                made.Clear();
            }
        }
    }
}
