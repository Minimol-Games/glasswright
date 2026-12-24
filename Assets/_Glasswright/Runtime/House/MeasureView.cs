using Glasswright.Core.House;
using Glasswright.Core.Windows;
using Glasswright.Framework.Picking;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C09 · a medição sobre o cômodo da visita, que é a mesma cena no HTML (scene: H.scene): a fita, a câmera de frente
    /// para a janela e o que se clica para anotar e para guardar a ficha.
    /// </summary>
    public sealed class MeasureView : MonoBehaviour
    {
        [Tooltip("Ligado só durante a medição.")]
        [SerializeField] private GameObject _root;

        [SerializeField] private MeasuringTapeView _tape;

        [Tooltip("\"Prender a ponta da fita\" e depois \"Medir: …\" (HTML: n.tP, n.tW).")]
        [SerializeField] private Hotspot _tapeSpot;

        [Tooltip("A moldura, com \"A casa faz\": anota tudo sem o instrumento (HTML: n.tA).")]
        [SerializeField] private Hotspot _autoSpot;

        [Tooltip("\"Guardar a ficha\", em qualquer lugar da tela (HTML: anywhere).")]
        [SerializeField] private Hotspot _keepSpot;

        [Tooltip("A câmera de frente para a janela; a altura segue o vão (HTML: H.CAM.med).")]
        [SerializeField] private Transform _cameraAnchor;

        [Tooltip("O z local do plano da fita (HTML: e.z + 0,16, com o z do three.js invertido).")]
        [SerializeField] private float _tapeZ = 2.84f;

        [Tooltip("A luz de trabalho sobre a janela (HTML: H.work, 2,2 na medição).")]
        [SerializeField] private Light _workLight;

        private MeasureLayout _layout;

        public MeasuringTapeView Tape => _tape;
        public Hotspot TapeSpot => _tapeSpot;
        public Hotspot AutoSpot => _autoSpot;
        public Hotspot KeepSpot => _keepSpot;
        public Transform CameraAnchor => _cameraAnchor;
        public float FieldOfView { get; private set; }

        /// <summary>Liga a medição sobre a janela da encomenda e enquadra a câmera.</summary>
        public void Show(MeasureLayout layout)
        {
            _layout = layout;
            _root.SetActive(true);
            var p = _cameraAnchor.localPosition;
            _cameraAnchor.localPosition = new Vector3((float)layout.Center.x, (float)layout.Center.y, p.z);
            FieldOfView = (float)layout.CameraFieldOfView;
            // HTML: H.work em (cx + 0,7; sill + 0,6·h; a 1,7 m da parede).
            var work = _workLight.transform;
            work.localPosition = new Vector3((float)layout.Center.x + 0.7f, (float)(layout.Center.y + 0.1 * layout.Height), work.localPosition.z);
            var spot = _autoSpot.transform;
            spot.localPosition = new Vector3((float)layout.Center.x, (float)layout.Center.y, spot.localPosition.z);
        }

        /// <summary>Tira os instrumentos da janela (HTML: exit da medição).</summary>
        public void Hide() => _root.SetActive(false);

        /// <summary>O ponto da linha da cota na cena, da posição 0 à 1.</summary>
        public Vector3 LinePoint(DimensionKind kind, bool end)
        {
            var line = _layout.Line(kind);
            var p = end ? line.End : line.Start;
            return _tape.transform.parent.TransformPoint(new Vector3((float)p.x, (float)p.y, _tapeZ));
        }

        /// <summary>Põe a fita na cota, esticada até <paramref name="position"/> (HTML: n.place e vis).</summary>
        public void SetTape(DimensionKind kind, double position, double tilt)
        {
            var line = _layout.Line(kind);
            var d = line.End - line.Start;
            var degrees = Mathf.Atan2((float)d.y, (float)d.x) + (float)tilt;
            _tape.Place(new Vector3((float)line.Start.x, (float)line.Start.y, _tapeZ), degrees * Mathf.Rad2Deg);
            _tape.SetLength((float)position * Mathf.Sqrt((float)(d.x * d.x + d.y * d.y)));
        }
    }
}
