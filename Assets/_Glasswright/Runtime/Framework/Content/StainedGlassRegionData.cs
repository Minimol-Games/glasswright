using System;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Framework.Content
{
    /// <summary>Uma região de cor do desenho, serializada no <see cref="StainedGlassCatalog"/> (HTML: Z2[id].regioes[i]).</summary>
    [Serializable]
    public sealed class StainedGlassRegionData
    {
        [SerializeField] private double2[] _points;
        [SerializeField] private string _color;
        [SerializeField] private string _glass;
        [SerializeField] private string _tag;

        public StainedGlassRegionData(double2[] points, string color, string glass, string tag)
        {
            _points = points;
            _color = color;
            _glass = glass;
            _tag = tag;
        }

        public double2[] Points => _points;

        /// <summary>Cor em hex (#RRGGBB), como no HTML.</summary>
        public string Color => _color;

        /// <summary>Tipo de vidro: catedral, opalescente, martelado, pintado, joia…</summary>
        public string Glass => _glass;

        /// <summary>Etiqueta do desenho (borda, raio, folha, fundo…).</summary>
        public string Tag => _tag;
    }
}
