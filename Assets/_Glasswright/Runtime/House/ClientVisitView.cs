using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C08 · a tela da visita ao cliente: um cômodo por cliente da cidade, e só o da encomenda fica ligado (HTML:
    /// ln("visita") com scene: H.scene, montada por buildClient(NV.cidade[eid])).
    /// </summary>
    public sealed class ClientVisitView : MonoBehaviour
    {
        [Tooltip("Os cômodos dos clientes (cozinha, sala, capela).")]
        [SerializeField] private VisitRoom[] _rooms = new VisitRoom[0];

        public IReadOnlyList<VisitRoom> Rooms => _rooms;

        /// <summary>Liga o cômodo <paramref name="id"/> e desliga os outros; null se ele ainda não tem prefab.</summary>
        public VisitRoom Show(string id)
        {
            VisitRoom shown = null;
            foreach (var r in _rooms)
            {
                if (r == null) continue;
                var on = r.Id == id;
                r.gameObject.SetActive(on);
                if (!on) continue;
                r.OpenWindow();
                shown = r;
            }
            return shown;
        }
    }
}
