using Glasswright.Core.House;
using Glasswright.Framework.Picking;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C07 · um cômodo de cliente montado para a visita: a janela quebrada, que leva à medição, e o objeto de história
    /// (o gato, a bola do Davy, a corda do sino). HTML: buildClient(room), H.boards e H.story.
    /// </summary>
    public sealed class VisitRoom : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // A janela fica no fundo, como na loja e na oficina (HouseHour.SunEuler).
        private const double SunYaw = 180;

        [Tooltip("O cômodo, o mesmo nome do HTML: cozinha, sala ou capela (NV.cidade).")]
        [SerializeField] private string _id;

        [Tooltip("A janela quebrada: \"Medir a janela\" depois da conversa (HTML: H.boards).")]
        [SerializeField] private Hotspot _window;

        [Tooltip("O objeto de história, com o verbo e a fala do cliente no hotspot (HTML: H.story, storyVerb, storyLine).")]
        [SerializeField] private Hotspot _story;

        [Tooltip("Opcional: a câmera do cômodo, quando o peitoril muda o enquadramento (HTML: H.CAM.front com cy).")]
        [SerializeField] private Transform _cameraAnchor;

        [Tooltip("Opcional: o campo de visão do cômodo; 0 usa o da tela (HTML: H.CAM.front.fov, 44 na capela).")]
        [SerializeField] private float _fieldOfView;

        [Tooltip("O centro do vão em x e a altura do peitoril, em metros (HTML: H.win.cx, sill).")]
        [SerializeField] private Vector2 _windowOrigin = new Vector2(-0.55f, 1.05f);

        [Tooltip("A luz de trabalho da medição (HTML: H.work 2,2, ou 2,2 · 1,2 na cozinha; dividida por pi na URP).")]
        [SerializeField] private float _workLightIntensity = 0.7f;

        [Tooltip("A claridade que entra pela janela quebrada; some com o pano da instalação (HTML: H.sun).")]
        [SerializeField] private Light _windowLight;

        [Tooltip("Opcional: para onde o objeto de história vai com a janela acesa, como o gato que acha a luz (HTML: H.react(1)).")]
        [SerializeField] private Transform _storyInTheLight;

        [Tooltip("O fogo do cômodo: forno, lareira ou velas (HTML: H.ovenL).")]
        [SerializeField] private Light _fire;

        [Tooltip("Onde o cliente fica de pé (HTML: H.fig.position).")]
        [SerializeField] private Transform _clientSpot;

        [Tooltip("O que brilha com o fogo: a boca do forno, a lareira, a chama da vela (HTML: H.ovenMat).")]
        [SerializeField] private Renderer[] _embers = new Renderer[0];

        [Tooltip("O céu atrás do vão (HTML: H.backdrop).")]
        [SerializeField] private Renderer _backdrop;

        [Tooltip("A luz de trabalho durante a conversa; a medição e a instalação têm a delas (HTML: H.work na visita).")]
        [SerializeField] private Light _visitLight;

        [Tooltip("Opcional: o rebote quente do forno, até a revelação (HTML: H.bounce na cozinha).")]
        [SerializeField] private Light _bounce;

        private MaterialPropertyBlock _props;
        private Vector3 _storyHome;
        private Quaternion _storyHomeRotation;
        private bool _reacted;

        public string Id => _id;
        public float WorkLightIntensity => _workLightIntensity;
        public Vector2 WindowOrigin => _windowOrigin;
        public Transform ClientSpot => _clientSpot;
        public Transform CameraAnchor => _cameraAnchor;
        public float FieldOfView => _fieldOfView;
        public Hotspot Window => _window;
        public Hotspot Story => _story;

        /// <summary>A janela quebrada, como na visita e na medição (HTML: H.mode "visita" e "medir").</summary>
        public void OpenWindow()
        {
            Settle();
            SetWindow(true);
        }

        /// <summary>O vão limpo, com o pano de obra atrás: nem as tábuas nem a claridade (HTML: H.mode "instal").</summary>
        public void CoverWindow()
        {
            Settle();
            SetWindow(false);
        }

        /// <summary>O cômodo reage à luz: o gato já está no quadrado de sol (HTML: H.react(1), sem o caminho até lá).</summary>
        public void ReactToTheLight()
        {
            if (_reacted || _story == null || _storyInTheLight == null) return;
            var t = _story.transform;
            (_storyHome, _storyHomeRotation, _reacted) = (t.localPosition, t.localRotation, true);
            t.SetPositionAndRotation(_storyInTheLight.position, _storyInTheLight.rotation);
        }

        /// <summary>
        /// A luz do cômodo na hora do dia e no que se faz nele (<see cref="ClientRoomLight"/>), e a do céu, que vale para
        /// a cena toda, na unidade do HTML. HTML: Wo().
        /// </summary>
        public float ApplyLight(int hour, ClientRoomMode mode)
        {
            if (_windowLight != null)
            {
                var e = HouseHour.SunEuler(ClientRoomLight.SunDirection(hour).x, ClientRoomLight.SunDirection(hour).y, SunYaw);
                _windowLight.transform.rotation = Quaternion.Euler((float)e.x, (float)e.y, 0);
                _windowLight.intensity = OverPi(ClientRoomLight.Sun(hour));
            }
            if (_fire != null) _fire.intensity = OverPi(ClientRoomLight.Fire(hour, mode, _id));
            if (_visitLight != null) _visitLight.enabled = mode == ClientRoomMode.Visit;
            if (_bounce != null) _bounce.enabled = ClientRoomLight.Bounce(mode, _id) > 0;
            foreach (var r in _embers) Glow(r, ClientRoomLight.Ember(hour));
            if (_backdrop != null) Glow(_backdrop, ClientRoomLight.Backdrop(hour));
            return (float)ClientRoomLight.Sky(hour, mode, _id);
        }

        private void Glow(Renderer target, double3 light)
        {
            _props ??= new MaterialPropertyBlock();
            _props.SetVector(BaseColorId, new Vector4((float)light.x, (float)light.y, (float)light.z, 1));
            target.SetPropertyBlock(_props);
        }

        // HTML: BRDF_Lambert divide por pi.
        private static float OverPi(double intensity) => (float)(intensity / System.Math.PI);

        // HTML: H.react(0), ao entrar.
        private void Settle()
        {
            if (!_reacted) return;
            _reacted = false;
            _story.transform.localPosition = _storyHome;
            _story.transform.localRotation = _storyHomeRotation;
        }

        private void SetWindow(bool broken)
        {
            if (_window != null) _window.gameObject.SetActive(broken);
            if (_windowLight != null) _windowLight.enabled = broken;
        }
    }
}
