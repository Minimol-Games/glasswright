using Glasswright.Core.House;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.House
{
    /// <summary>
    /// O gato da loja (C01): põe a estação no lugar da hora (HTML: catSync, CASA-05). Os três lugares e as legendas
    /// ficam no prefab da estação; o colisor e o modelo giram junto com a raiz.
    /// </summary>
    public sealed class ShopCatView : MonoBehaviour
    {
        [Tooltip("Manhã (balcão), tarde (poça de sol do janelão) e noite (lamparina), na ordem de ShopCat.")]
        [SerializeField] private CatSpot[] _spots = new CatSpot[ShopCat.Count];

        /// <summary>O lugar atual (ShopCat.Counter, SunPool ou Lamp).</summary>
        public int Spot { get; private set; }

        public CatSpot Current => _spots[Spot];

        public LocalizedString Caption => _spots.Length > Spot ? _spots[Spot].Caption : null;

        [Tooltip("O enquadramento de perto (StationZoom), que acompanha o lugar sem girar com o gato.")]
        [SerializeField] private Transform _zoomView;

        [Tooltip("Onde a câmera fica em relação ao lugar, no espaço do cômodo (HTML: cam.pos = lugar + (-0,5; 0,75; 1,75), z espelhado).")]
        [SerializeField] private Vector3 _zoomOffset = new Vector3(-0.5f, 0.75f, -1.75f);

        [Tooltip("Para onde a câmera olha, acima do lugar (HTML: cam.tgt = lugar + 0,2 em y).")]
        [SerializeField] private float _zoomTargetAbove = 0.2f;

        public void Place(int hour)
        {
            Spot = Mathf.Min(ShopCat.Spot(hour), _spots.Length - 1);
            if (Spot < 0) return;
            var s = _spots[Spot];
            transform.localPosition = s.Position;
            transform.localRotation = Quaternion.Euler(0f, s.Yaw, 0f);
            PlaceZoomView(s.Position);
        }

        // HTML: catSync move stg.cam junto com o gato.
        private void PlaceZoomView(Vector3 spot)
        {
            if (_zoomView == null) return;
            var room = transform.parent;
            var pos = room != null ? room.TransformPoint(spot + _zoomOffset) : spot + _zoomOffset;
            var tgtLocal = spot + new Vector3(0f, _zoomTargetAbove, 0f);
            var tgt = room != null ? room.TransformPoint(tgtLocal) : tgtLocal;
            _zoomView.SetPositionAndRotation(pos, Quaternion.LookRotation(tgt - pos, Vector3.up));
        }
    }
}
