using System;
using System.Collections.Generic;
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

        [Tooltip("Os cômodos da casa (instâncias dos prefabs Room_*), ligados na cena.")]
        [SerializeField] private Room[] _rooms = new Room[0];

        public IReadOnlyList<Room> Rooms => _rooms;

        /// <summary>O cômodo à vista, ou null antes do primeiro <see cref="Show"/>.</summary>
        public Room Current { get; private set; }

        public Room Find(string id)
        {
            foreach (var r in _rooms)
                if (r != null && r.Id == id) return r;
            return null;
        }

        /// <summary>Mostra o cômodo e corta a câmera para ele.</summary>
        public Room Show(string id)
        {
            var room = Find(id) ?? throw new ArgumentException($"Cômodo sem prefab na cena: {id}", nameof(id));
            foreach (var r in _rooms)
                if (r != null) r.gameObject.SetActive(r == room);

            var anchor = room.CameraAnchor != null ? room.CameraAnchor : room.transform;
            _camera.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            _camera.fieldOfView = room.FieldOfView;
            Current = room;
            return room;
        }
    }
}
