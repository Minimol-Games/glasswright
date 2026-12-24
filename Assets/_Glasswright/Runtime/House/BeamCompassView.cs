using Glasswright.Core.House;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C09 · o compasso de vara na cena: o lápis na nascente esquerda, a ponta seca que corre pela corda e o risco de giz
    /// que aquele centro daria, dos dois lados (HTML: cmp e setComp). A origem fica na nascente esquerda do vão.
    /// </summary>
    public sealed class BeamCompassView : MonoBehaviour
    {
        private const int ArcPoints = 49;

        [Tooltip("A vara, com 1 m no +x local (HTML: cmp.vara).")]
        [SerializeField] private Transform _beam;

        [Tooltip("A ponta seca com o pegador (HTML: cmp.grip, cmp.seca).")]
        [SerializeField] private Transform _point;

        [Tooltip("A caixa de clique, do lápis à ponta seca.")]
        [SerializeField] private BoxCollider _box;

        [Tooltip("Os dois arcos de giz: o da esquerda e o espelhado (HTML: cmp.arcos).")]
        [SerializeField] private LineRenderer[] _arcs = new LineRenderer[2];

        [Tooltip("O giz (HTML: #f1eee4).")]
        [SerializeField] private Material _chalk;

        [Tooltip("O giz que deita na pedra (HTML: #ffe9a0).")]
        [SerializeField] private Material _chalkOnStone;

        private readonly Vector3[] _points = new Vector3[ArcPoints];

        /// <summary>O raio aberto, em cm.</summary>
        public float Radius { get; private set; }

        /// <summary>O giz deita na pedra (HTML: coin).</summary>
        public bool OnTheStone { get; private set; }

        /// <summary>Abre o compasso num raio e risca o giz (HTML: setComp).</summary>
        public void Set(MeasureLayout layout, double radiusCm, bool onTheStone)
        {
            Radius = (float)radiusCm;
            OnTheStone = onTheStone;
            var r = Radius / 100;
            _beam.localScale = new Vector3(r, 1, 1);
            _point.localPosition = new Vector3(r, 0, 0);
            var size = _box.size;
            _box.center = new Vector3(r / 2, 0.01f, 0);
            _box.size = new Vector3(r + 0.1f, size.y, size.z);
            var origin = transform.localPosition;
            for (var side = 0; side < _arcs.Length; side++)
            {
                for (var i = 0; i < ArcPoints; i++)
                {
                    var p = layout.ChalkArc(radiusCm, i / (ArcPoints - 1.0), mirrored: side == 1);
                    _points[i] = new Vector3((float)p.x - origin.x, (float)p.y - origin.y, 0);
                }
                _arcs[side].positionCount = ArcPoints;
                _arcs[side].SetPositions(_points);
                _arcs[side].sharedMaterial = onTheStone ? _chalkOnStone : _chalk;
            }
        }
    }
}
