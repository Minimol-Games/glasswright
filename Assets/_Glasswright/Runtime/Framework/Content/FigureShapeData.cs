using System;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Framework.Content
{
    /// <summary>Uma figura das peças figurativas, serializada no <see cref="FigureCatalog"/> (HTML: ftq_figPts).</summary>
    [Serializable]
    public sealed class FigureShapeData
    {
        [SerializeField] private string _name;
        [SerializeField] private double2[] _points;

        public FigureShapeData(string name, double2[] points)
        {
            _name = name;
            _points = points;
        }

        /// <summary>Nome da figura no HTML (estrela, folha, coracao…).</summary>
        public string Name => _name;

        /// <summary>Contorno normalizado em [−1, 1], com as curvas já calculadas.</summary>
        public double2[] Points => _points;
    }
}
