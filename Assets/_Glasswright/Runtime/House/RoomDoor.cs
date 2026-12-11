using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// Marca uma estação como porta para outro cômodo (HTML: station.kind = "room", station.to). Fica no mesmo objeto
    /// do <see cref="Glasswright.Framework.Picking.Hotspot"/>; quem ouve a ativação decide entrar no cômodo.
    /// </summary>
    public sealed class RoomDoor : MonoBehaviour
    {
        [Tooltip("Id do cômodo do outro lado (frente, oficina, patio).")]
        [SerializeField] private string _target;

        public string Target => _target;
    }
}
