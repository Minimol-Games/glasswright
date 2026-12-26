using Glasswright.Framework.Picking;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C17 · o gramofone de perto: as capas no gabinete, o disco no prato, a agulha e a manivela. Trocar de disco e
    /// mover a agulha são cortes (decisão 6). HTML: ln("vitrola"), n.sl, a.arm e n.update.
    /// </summary>
    public sealed class GramophoneView : MonoBehaviour
    {
        // HTML: i.up = 0,5 no disco do prato e 1 no que está sob o cursor; y += up · 0,05, z += up · 0,06, rx −= up · 0,1.
        private const float CurrentRise = 0.5f;
        private const float RiseUp = 0.05f;
        private const float RiseForward = 0.06f;
        private const float RiseTilt = 0.1f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Tooltip("As capas, na ordem do catálogo: a da casa e as N.º 1 a 12.")]
        [SerializeField] private Hotspot[] _sleeves = new Hotspot[0];

        [Tooltip("O contorno claro de cada capa, à vista na do disco do prato.")]
        [SerializeField] private GameObject[] _outlines = new GameObject[0];

        [Tooltip("O prato, que gira com o disco.")]
        [SerializeField] private Transform _platter;

        [Tooltip("O rótulo do disco no prato.")]
        [SerializeField] private Renderer _label;

        [SerializeField] private Transform _arm;

        [SerializeField] private Transform _crank;

        [SerializeField] private Hotspot _armSpot;

        [SerializeField] private Hotspot _crankSpot;

        [Tooltip("O cavalete com a capa do disco que toca.")]
        [SerializeField] private Hotspot _easelSpot;

        [Tooltip("A revista do catálogo, em cima do gabinete.")]
        [SerializeField] private Hotspot _catalogueSpot;

        [Tooltip("O braço levantado (HTML: armRest).")]
        [SerializeField] private Vector3 _armRest = new Vector3(18.33f, 17.19f, 0);

        [Tooltip("A agulha no disco (HTML: armPlay).")]
        [SerializeField] private Vector3 _armPlay = new Vector3(0, -20.63f, 0);

        [Tooltip("Graus por segundo do prato: 78 rotações por minuto (HTML: 8,17 rad/s).")]
        [SerializeField] private float _spin = 468.1f;

        private Vector3[] _homes;
        private Quaternion[] _tilts;
        private int _raised = -1;
        private int _current = -1;

        public int SleeveCount => _sleeves.Length;

        public Hotspot ArmSpot => _armSpot;

        public Hotspot CrankSpot => _crankSpot;

        public Hotspot EaselSpot => _easelSpot;

        public Hotspot CatalogueSpot => _catalogueSpot;

        public Transform Crank => _crank;

        /// <summary>A agulha está no disco (testes).</summary>
        public bool NeedleDown { get; private set; }

        public Hotspot Sleeve(int index) => _sleeves[index];

        /// <summary>A capa do hotspot, ou −1.</summary>
        public int SleeveOf(Hotspot h) => h == null ? -1 : System.Array.IndexOf(_sleeves, h);

        /// <summary>Põe o disco no prato e a agulha no lugar.</summary>
        /// <param name="record">O índice do disco no catálogo; o da casa é o 0.</param>
        /// <param name="color">A cor do rótulo.</param>
        public void Show(int record, Color color, bool playing)
        {
            _current = record;
            NeedleDown = playing;
            var block = new MaterialPropertyBlock();
            _label.GetPropertyBlock(block);
            block.SetColor(BaseColor, color);
            _label.SetPropertyBlock(block);
            _arm.localRotation = Quaternion.Euler(playing ? _armPlay : _armRest);
            // HTML: a capa da casa está no cavalete enquanto o disco dela está no prato.
            _sleeves[0].gameObject.SetActive(record != 0);
            PlaceSleeves();
        }

        /// <summary>Ergue a capa sob o cursor ou no foco; −1 baixa todas.</summary>
        public void Raise(int index)
        {
            if (index == _raised) return;
            _raised = index;
            PlaceSleeves();
        }

        /// <summary>A manivela em voltas (HTML: rotation.x = k · 6π).</summary>
        public void TurnCrank(double turns) =>
            _crank.localRotation = Quaternion.AngleAxis((float)(-turns * 360), Vector3.right);

        private void Update() => _platter.Rotate(0, _spin * Time.deltaTime, 0, Space.Self);

        private void PlaceSleeves()
        {
            if (_homes == null)
            {
                _homes = new Vector3[_sleeves.Length];
                _tilts = new Quaternion[_sleeves.Length];
                for (var i = 0; i < _sleeves.Length; i++)
                {
                    _homes[i] = _sleeves[i].transform.localPosition;
                    _tilts[i] = _sleeves[i].transform.localRotation;
                }
            }
            for (var i = 0; i < _sleeves.Length; i++)
            {
                var up = i == _raised ? 1 : i == _current ? CurrentRise : 0;
                // A capa da casa só sobe; as do gabinete também vêm para a frente (HTML: i.i && …).
                _sleeves[i].transform.localPosition = _homes[i] + new Vector3(0, up * RiseUp, i == 0 ? 0 : -up * RiseForward);
                _sleeves[i].transform.localRotation = Quaternion.AngleAxis(up * RiseTilt * Mathf.Rad2Deg, Vector3.right) * _tilts[i];
                _outlines[i].SetActive(i == _current);
            }
        }
    }
}
