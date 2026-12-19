using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.House
{
    /// <summary>
    /// O lugar e o vitral de uma encomenda, para as etiquetas do muro dos despachos (HTML: NV.lugar e M2[eid].vitral),
    /// ligados no Inspector.
    /// </summary>
    [Serializable]
    public struct OrderPlaceText
    {
        [Tooltip("Id da encomenda (E01, E02…).")]
        public string OrderId;

        [Tooltip("Id do vitral da encomenda (V01…, B01, B02), como em glass.name.*.")]
        public string StainedGlass;

        [Tooltip("O lugar da encomenda; vazio quando o HTML não tem (NV.lugar).")]
        public LocalizedString Place;
    }
}
