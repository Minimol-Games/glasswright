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

        public void Place(int hour)
        {
            Spot = Mathf.Min(ShopCat.Spot(hour), _spots.Length - 1);
            if (Spot < 0) return;
            var s = _spots[Spot];
            transform.localPosition = s.Position;
            transform.localRotation = Quaternion.Euler(0f, s.Yaw, 0f);
        }
    }
}
