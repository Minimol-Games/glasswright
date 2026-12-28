using Glasswright.Framework.Picking;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C07 · um cômodo de cliente montado para a visita: a janela quebrada, que leva à medição, e o objeto de história
    /// (o gato, a bola do Davy, a corda do sino). HTML: buildClient(room), H.boards e H.story.
    /// </summary>
    public sealed class VisitRoom : MonoBehaviour
    {
        [Tooltip("O cômodo, o mesmo nome do HTML: cozinha, sala ou capela (NV.cidade).")]
        [SerializeField] private string _id;

        [Tooltip("A janela quebrada: \"Medir a janela\" depois da conversa (HTML: H.boards).")]
        [SerializeField] private Hotspot _window;

        [Tooltip("O objeto de história, com o verbo e a fala do cliente no hotspot (HTML: H.story, storyVerb, storyLine).")]
        [SerializeField] private Hotspot _story;

        [Tooltip("Opcional: a câmera do cômodo, quando o peitoril muda o enquadramento (HTML: H.CAM.front com cy).")]
        [SerializeField] private Transform _cameraAnchor;

        [Tooltip("O centro do vão em x e a altura do peitoril, em metros (HTML: H.win.cx, sill).")]
        [SerializeField] private Vector2 _windowOrigin = new Vector2(-0.55f, 1.05f);

        [Tooltip("A luz de trabalho da medição (HTML: H.work 2,2, ou 2,2 · 1,2 na cozinha; dividida por pi na URP).")]
        [SerializeField] private float _workLightIntensity = 0.7f;

        [Tooltip("A luz ambiente do cômodo, em relação à da tela (HTML: a cozinha tem 1,6 até a revelação).")]
        [SerializeField] private float _ambientBoost = 1;

        [Tooltip("A claridade que entra pela janela quebrada; some com o pano da instalação (HTML: H.sun).")]
        [SerializeField] private Light _windowLight;

        [Tooltip("Opcional: para onde o objeto de história vai com a janela acesa, como o gato que acha a luz (HTML: H.react(1)).")]
        [SerializeField] private Transform _storyInTheLight;

        [Tooltip("O fogo do cômodo: forno, lareira ou velas (HTML: H.ovenL).")]
        [SerializeField] private Light _fire;

        [Tooltip("Onde o cliente fica de pé (HTML: H.fig.position).")]
        [SerializeField] private Transform _clientSpot;

        private float _fireIntensity = -1;
        private Vector3 _storyHome;
        private Quaternion _storyHomeRotation;
        private bool _reacted;

        public string Id => _id;
        public float WorkLightIntensity => _workLightIntensity;
        public float AmbientBoost => _ambientBoost;
        public Vector2 WindowOrigin => _windowOrigin;
        public Transform ClientSpot => _clientSpot;
        public Transform CameraAnchor => _cameraAnchor;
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

        /// <summary>O fogo mais forte ou mais fraco, em relação ao da visita (HTML: H.ovenL.intensity = n.oven).</summary>
        public void SetFire(float amount)
        {
            if (_fire == null) return;
            if (_fireIntensity < 0) _fireIntensity = _fire.intensity;
            _fire.intensity = _fireIntensity * amount;
        }

        // HTML: H.react(0), ao entrar.
        private void Settle()
        {
            SetFire(1);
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
