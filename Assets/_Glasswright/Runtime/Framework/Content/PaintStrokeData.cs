using System;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Framework.Content
{
    /// <summary>Um traço de grisalha do desenho, serializado no <see cref="StainedGlassCatalog"/> (HTML: pintura[]).</summary>
    [Serializable]
    public sealed class PaintStrokeData
    {
        [SerializeField] private double _width;
        [SerializeField] private double2[] _points;

        public PaintStrokeData(double width, double2[] points)
        {
            _width = width;
            _points = points;
        }

        public double Width => _width;
        public double2[] Points => _points;
    }
}
