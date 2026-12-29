using System;
using System.Collections.Generic;
using Glasswright.Core.House;
using Glasswright.Framework.Picking;
using Glasswright.Framework.Rendering;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// Mostra um cômodo por vez: liga a raiz dele, desliga os outros e leva a câmera ao enquadramento do cômodo por
    /// corte (sem tween; decisão 6 do plano). HTML: j0 troca a cena e a câmera do cômodo (L25990).
    /// </summary>
    public sealed class HouseView : MonoBehaviour
    {
        [SerializeField] private Camera _camera;

        [Tooltip("O fundo das telas sem luz por hora (HTML: scene.background 0x0b0b0d).")]
        [SerializeField] private Color _closedBackdrop = new Color32(0x0b, 0x0b, 0x0d, 0xff);

        [Tooltip("O tom final da imagem da casa, com a vinheta (no objeto da câmera).")]
        [SerializeField] private NeutralToneCamera _tone;

        [Tooltip("O marcador do próximo passo (HTML: marker, esfera laranja sobre a estação).")]
        [SerializeField] private Transform _marker;

        [Tooltip("Quanto o marcador fica acima do topo da caixa da estação, em metros (HTML: box.max.y + 0,32).")]
        [SerializeField] private float _markAbove = 0.32f;

        [Tooltip("Os cômodos da casa (instâncias dos prefabs Room_*), ligados na cena.")]
        [SerializeField] private Room[] _rooms = new Room[0];

        [Tooltip("As telas 3D da casa (instâncias dos prefabs Screen_*), ligadas na cena.")]
        [SerializeField] private HouseScreen[] _screens = new HouseScreen[0];

        /// <summary>
        /// Liga ou desliga a câmera da casa (e o que está no objeto dela, como o AudioListener): a bancada traz a câmera
        /// dela por cima (HTML: GW.show("bench") cobre o palco da casa).
        /// </summary>
        public bool CameraActive => _camera != null && _camera.gameObject.activeSelf;

        /// <summary>Liga ou desliga a câmera da casa (ver <see cref="CameraActive"/>).</summary>
        public void SetCameraActive(bool on)
        {
            if (_camera != null) _camera.gameObject.SetActive(on);
        }

        public IReadOnlyList<Room> Rooms => _rooms;

        public IReadOnlyList<HouseScreen> Screens => _screens;

        /// <summary>A tela 3D à vista, ou null quando o que se vê é o cômodo.</summary>
        public HouseScreen CurrentScreen { get; private set; }

        /// <summary>O cômodo à vista, ou null antes do primeiro <see cref="Show"/>.</summary>
        public Room Current { get; private set; }

        /// <summary>A hora do dia aplicada aos cômodos (C04); ver <see cref="SetHour"/>.</summary>
        public int Hour { get; private set; }

        /// <summary>
        /// Põe todos os cômodos na hora (HTML: Nh aplica o ENV da hora a cada cômodo) e o ambiente do cômodo à vista.
        /// </summary>
        public void SetHour(int hour)
        {
            Hour = HouseHour.Wrap(hour);
            foreach (var r in _rooms)
                if (r != null && r.Lighting != null) r.Lighting.Apply(Hour);
            if (Current != null && Current.Lighting != null) ApplyScene(Current.Lighting);
        }

        public Transform Marker => _marker;

        /// <summary>A estação sob o marcador, ou null com ele escondido.</summary>
        public Hotspot MarkedStation { get; private set; }

        /// <summary>
        /// Põe o marcador sobre a estação do cômodo à vista, no centro da caixa e acima dela, ou o esconde (id nulo ou
        /// estação que o cômodo não tem). HTML: ev.
        /// </summary>
        public void ShowMarker(string stationId)
        {
            var station = Current != null && stationId != null ? Current.Station(stationId) : null;
            MarkedStation = station;
            if (_marker == null) return;
            _marker.gameObject.SetActive(station != null);
            if (station == null) return;
            var col = station.GetComponent<Collider>();
            var box = col != null ? col.bounds : new Bounds(station.transform.position, Vector3.zero);
            var y = Current.MarkHeight(stationId) ?? box.max.y + _markAbove;
            _marker.position = new Vector3(box.center.x, y, box.center.z);
        }

        public Room Find(string id)
        {
            foreach (var r in _rooms)
                if (r != null && r.Id == id) return r;
            return null;
        }

        /// <summary>A estação vista de perto, ou null na vista do cômodo (HTML: ie.mode "zoom" e ie.zoom).</summary>
        public Hotspot Zoomed { get; private set; }

        /// <summary>Corta a câmera para o enquadramento de perto da estação (HTML: Pf → ei(Sn(), n.cam)).</summary>
        public bool Zoom(Hotspot station)
        {
            var zoom = station != null ? station.GetComponent<StationZoom>() : null;
            if (zoom == null || zoom.View == null) return false;
            _camera.transform.SetPositionAndRotation(zoom.View.position, zoom.View.rotation);
            _camera.fieldOfView = zoom.FieldOfView;
            Zoomed = station;
            RefreshVignette();
            return true;
        }

        /// <summary>Volta a câmera ao enquadramento do cômodo (HTML: em, ei(Sn(), Sn().home)).</summary>
        public void Unzoom()
        {
            Zoomed = null;
            if (Current != null) CutToRoom(Current);
            RefreshVignette();
        }

        private void CutToRoom(Room room)
        {
            var anchor = room.CameraAnchor != null ? room.CameraAnchor : room.transform;
            _camera.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            _camera.orthographic = false;
            _camera.fieldOfView = room.FieldOfView;
        }

        /// <summary>Movimento reduzido (A10): a poeira, o facho azul da vitrine e o fogão ficam parados, em todos os cômodos e telas.</summary>
        public void HoldDust(bool still)
        {
            foreach (var r in _rooms)
                if (r != null) HoldDust(r, still);
            foreach (var x in _screens)
                if (x != null) HoldDust(x, still);
        }

        private static void HoldDust(Component place, bool still)
        {
            foreach (var dust in place.GetComponentsInChildren<SunDust>(true)) dust.Still = still;
            foreach (var window in place.GetComponentsInChildren<ShopWindowView>(true)) window.Still = still;
            foreach (var stove in place.GetComponentsInChildren<StoveView>(true)) stove.Still = still;
        }

        /// <summary>Mostra o cômodo e corta a câmera para ele.</summary>
        public Room Show(string id)
        {
            var room = Find(id) ?? throw new ArgumentException($"Cômodo sem prefab na cena: {id}", nameof(id));
            foreach (var r in _rooms)
                if (r != null) r.gameObject.SetActive(r == room);
            SetScreen(null);

            Zoomed = null;
            CutToRoom(room);
            Current = room;
            RefreshVignette();
            if (room.Lighting != null)
            {
                if (room.Lighting.Hour != Hour) room.Lighting.Apply(Hour);
                ApplyScene(room.Lighting);
            }
            return room;
        }

        public HouseScreen FindScreen(string id)
        {
            foreach (var x in _screens)
                if (x != null && x.Id == id) return x;
            return null;
        }

        /// <summary>
        /// Mostra a tela 3D no lugar do cômodo e corta a câmera para a vista de cima, ortográfica (HTML: camDef).
        /// O cômodo fica desligado até <see cref="Show"/> voltar a ele.
        /// </summary>
        public HouseScreen ShowScreen(string id)
        {
            var screen = FindScreen(id) ?? throw new ArgumentException($"Tela sem prefab na cena: {id}", nameof(id));
            foreach (var r in _rooms)
                if (r != null) r.gameObject.SetActive(false);
            Zoomed = null;
            ShowMarker(null);
            SetScreen(screen);
            if (screen.FieldOfView > 0)
            {
                // HTML: a visita usa a câmera em perspectiva do cômodo do cliente (H.CAM.front).
                CutScreenPerspective(screen.CameraAnchor, screen.FieldOfView);
            }
            else CutScreenCamera(screen.CameraAnchor, screen.OrthographicSize);
            if (screen.Lighting != null)
            {
                screen.Lighting.Apply(Hour);
                ApplyScene(screen.Lighting);
            }
            else
            {
                screen.ApplyAmbient();
                _camera.backgroundColor = _closedBackdrop;
            }
            return screen;
        }

        private void ApplyScene(RoomHourLighting lighting)
        {
            lighting.ApplyAmbient();
            _camera.backgroundColor = lighting.Backdrop;
        }

        /// <summary>Corta a câmera em perspectiva da tela para outra pose (o cômodo do cliente com outro peitoril).</summary>
        public void CutScreenPerspective(Transform anchor, float fieldOfView)
        {
            _camera.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            _camera.orthographic = false;
            _camera.fieldOfView = fieldOfView;
        }

        /// <summary>
        /// Corta a câmera ortográfica da tela para outra pose (ler a carta de perto, voltar à mesa). HTML: ei(n, …) no
        /// zoomRead, sem o tween (decisão 6).
        /// </summary>
        public void CutScreenCamera(Transform anchor, float orthographicSize)
        {
            _camera.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            _camera.orthographic = true;
            _camera.orthographicSize = orthographicSize;
        }

        private void SetScreen(HouseScreen screen)
        {
            foreach (var x in _screens)
                if (x != null) x.gameObject.SetActive(x == screen);
            CurrentScreen = screen;
            RefreshVignette();
        }

        // HTML: body.gwPaper esconde a vinheta no mapa, nas memórias e de perto no quadro e na foto.
        private void RefreshVignette()
        {
            if (_tone == null) return;
            var near = Zoomed != null && Current != null ? Current.StationId(Zoomed) : null;
            var screen = CurrentScreen != null ? CurrentScreen.Id : null;
            _tone.Vignette = screen != ScreenIds.Map && screen != ScreenIds.Memories && near != "quadro" && near != "foto";
        }
    }
}
