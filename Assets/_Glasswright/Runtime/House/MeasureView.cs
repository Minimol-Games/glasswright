using Glasswright.Core.House;
using Glasswright.Core.Windows;
using Glasswright.Framework.Picking;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C09 · a medição sobre o cômodo da visita, que é a mesma cena no HTML (scene: H.scene): os três instrumentos, a câmera de
    /// frente para a janela e o que se clica para anotar e para guardar a ficha.
    /// </summary>
    public sealed class MeasureView : MonoBehaviour
    {
        [Tooltip("Ligado só durante a medição.")]
        [SerializeField] private GameObject _root;

        [SerializeField] private MeasuringTapeView _tape;

        [Tooltip("\"Prender a ponta da fita\" e depois \"Medir: …\" (HTML: n.tP, n.tW).")]
        [SerializeField] private Hotspot _tapeSpot;

        [Tooltip("A régua dobrável, para a flecha (HTML: reg, n.tPr, n.tG).")]
        [SerializeField] private FoldingRuleView _rule;
        [SerializeField] private Hotspot _ruleSpot;

        [Tooltip("O compasso de vara, para o raio da ogiva (HTML: cmp, n.tPc, n.tC).")]
        [SerializeField] private BeamCompassView _compass;
        [SerializeField] private Hotspot _compassSpot;

        [Tooltip("As duas impostas de pedra na nascente do arco (HTML: H.medStones).")]
        [SerializeField] private Transform[] _stones = new Transform[2];

        [Tooltip("O cordel de uma imposta à outra, com 1 m no x local; aparece depois da cota da nascente (HTML: cordel).")]
        [SerializeField] private Transform _cord;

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
        public FoldingRuleView Rule => _rule;
        public BeamCompassView Compass => _compass;
        public Hotspot TapeSpot => _tapeSpot;
        public Hotspot AutoSpot => _autoSpot;
        public Hotspot KeepSpot => _keepSpot;
        public Transform CameraAnchor => _cameraAnchor;
        public float FieldOfView { get; private set; }

        /// <summary>Liga a medição sobre a janela da encomenda e enquadra a câmera.</summary>
        public void Show(MeasureLayout layout, float workLight)
        {
            _layout = layout;
            _root.SetActive(true);
            var p = _cameraAnchor.localPosition;
            _cameraAnchor.localPosition = new Vector3((float)layout.Center.x, (float)layout.Center.y, p.z);
            FieldOfView = (float)layout.CameraFieldOfView;
            // HTML: H.work em (cx + 0,7; sill + 0,6·h; a 1,7 m da parede).
            var work = _workLight.transform;
            work.localPosition = new Vector3((float)layout.Center.x + 0.7f, (float)(layout.Center.y + 0.1 * layout.Height), work.localPosition.z);
            _workLight.intensity = workLight;
            ShowSpring();
            var spot = _autoSpot.transform;
            spot.localPosition = new Vector3((float)layout.Center.x, (float)layout.Center.y, spot.localPosition.z);
        }

        // A marca física da nascente: as duas impostas e a corda (HTML: arcoF).
        private void ShowSpring()
        {
            var arch = _layout.SpringY > _layout.Center.y - _layout.Height / 2;
            var y = (float)_layout.SpringY;
            var x = (float)_layout.Center.x;
            var half = (float)_layout.Width / 2;
            for (var i = 0; i < _stones.Length; i++)
            {
                _stones[i].gameObject.SetActive(arch);
                _stones[i].localPosition = new Vector3(x + (i == 0 ? -1 : 1) * (half + 0.04f), y, _stones[i].localPosition.z);
            }
            _cord.localPosition = new Vector3(x, y, _cord.localPosition.z);
            _cord.localScale = new Vector3(2 * half + 0.06f, 1, 1);
            _rule.transform.localPosition = new Vector3(x, y, _rule.transform.localPosition.z);
            _compass.transform.localPosition = new Vector3(x - half, y, _compass.transform.localPosition.z);
        }

        /// <summary>Onde se prende e se puxa cada instrumento.</summary>
        public Hotspot Spot(MeasuringTool tool) => tool switch
        {
            MeasuringTool.FoldingRule => _ruleSpot,
            MeasuringTool.BeamCompass => _compassSpot,
            _ => _tapeSpot,
        };

        /// <summary>Tira os três instrumentos (HTML: n.place sem instrumento, "A casa faz").</summary>
        public void HideInstruments()
        {
            _tape.gameObject.SetActive(false);
            _rule.gameObject.SetActive(false);
            _compass.gameObject.SetActive(false);
            _cord.gameObject.SetActive(false);
        }

        /// <summary>Põe na janela o instrumento da cota da vez, onde a sessão diz (HTML: n.place e vis).</summary>
        public void SetInstrument(MeasureSession session, double tilt)
        {
            var kind = session.Current.Kind;
            var tool = session.Current.Tool;
            _tape.gameObject.SetActive(tool == MeasuringTool.Tape);
            _rule.gameObject.SetActive(tool == MeasuringTool.FoldingRule);
            _compass.gameObject.SetActive(tool == MeasuringTool.BeamCompass);
            _cord.gameObject.SetActive(tool != MeasuringTool.Tape);
            if (tool == MeasuringTool.Tape) SetTape(kind, session.Position, tilt);
            else if (tool == MeasuringTool.FoldingRule)
            {
                var line = _layout.Line(kind);
                _rule.SetLength((float)(session.Position * (line.End.y - line.Start.y)));
            }
            else _compass.Set(_layout, session.ReadingAt(session.Position), session.Touching);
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

        private void SetTape(DimensionKind kind, double position, double tilt)
        {
            var line = _layout.Line(kind);
            var d = line.End - line.Start;
            var degrees = Mathf.Atan2((float)d.y, (float)d.x) + (float)tilt;
            _tape.Place(new Vector3((float)line.Start.x, (float)line.Start.y, _tapeZ), degrees * Mathf.Rad2Deg);
            _tape.SetLength((float)position * Mathf.Sqrt((float)(d.x * d.x + d.y * d.y)));
        }
    }
}
