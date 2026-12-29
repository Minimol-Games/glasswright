using Glasswright.Core.House;
using Glasswright.Framework.Picking;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.House
{
    /// <summary>
    /// C11 · a mesa do correio (V03): a pilha de cartas do canto, o item no centro e a carta aberta. O que aparece vem
    /// do Core (<see cref="MailDeskSession"/>). Os objetos trocam por corte, sem o deslizar do HTML (decisão 6).
    /// HTML: correio n.pile e n.refreshPile, l (a carta com lacre), k (a carta aberta), n.next, n.fx (zoomRead).
    /// </summary>
    public sealed class MailDeskView : MonoBehaviour
    {
        [Tooltip("As folhas da pilha, de baixo para cima (HTML: n.pile, 4 folhas).")]
        [SerializeField] private GameObject[] _pile = new GameObject[0];

        [Tooltip("A carta fechada no centro, com o lacre (HTML: l).")]
        [SerializeField] private Hotspot _letter;

        [Tooltip("A carta aberta na mesa (HTML: k, 0,42 × 0,57 m), com o papel desenhado.")]
        [SerializeField] private Hotspot _paper;

        [Header("Verbos da carta aberta (HTML: correio rt verb)")]
        [Tooltip("Ler e guardar (GWt d6a92990): a carta da Ada e as avulsas.")]
        [SerializeField] private LocalizedString _readVerb;

        [Tooltip("Aceitar a encomenda (carta.btnAceitar, GWt 901e43b2).")]
        [SerializeField] private LocalizedString _acceptVerb;

        [Tooltip("Guardar no quadro (carta.btnGuardar, GWt 08219aca).")]
        [SerializeField] private LocalizedString _guardVerb;

        [Tooltip("Guardar na parede (GWt 0a1dfb46): os agradecimentos.")]
        [SerializeField] private LocalizedString _wallVerb;

        [Tooltip("Pose da câmera para ler a carta (HTML: zoomRead \"carta\", pos (0,06; 3; −0,02)).")]
        [SerializeField] private Transform _readView;

        [Tooltip("Meia altura vista ao ler (HTML: camDef.ortho / 2 / zoom 1,62).")]
        [SerializeField] private float _readSize = 0.324f;

        [Tooltip("O papel que vem junto da carta de encomenda (HTML: attP), ao lado da carta aberta.")]
        [SerializeField] private GameObject _attachment;

        [Tooltip("A caixa de clique do papel junto da carta, filha do papel da carta: clicar no bilhete ou no esboço é clicar na carta (HTML: rt obj [k, attP, attL]).")]
        [SerializeField] private GameObject _attachmentClick;

        [Tooltip("A planta azul das encomendas por correio (HTML: attL), com o verbo \"Ver a planta\".")]
        [SerializeField] private Hotspot _plan;

        [Tooltip("Pose da câmera para ver a planta (HTML: zoomRead \"planta\", pos (attL.x, 3, attL.z)).")]
        [SerializeField] private Transform _planView;

        [Tooltip("Meia altura vista na planta (HTML: camDef.ortho / 2 / zoom 3).")]
        [SerializeField] private float _planSize = 0.175f;

        [Header("Maço (HTML: g, 0,26 × 0,012 × 0,17 m, com o barbante M e a ponta _)")]
        [Tooltip("O maço amarrado com barbante: pagamento, pacote de ferramentas ou disco.")]
        [SerializeField] private Hotspot _bundle;

        [Tooltip("Puxar o barbante (GWt 941a8af3).")]
        [SerializeField] private LocalizedString _pullVerb;

        [Header("Carta fechada (HTML: a, n.spHome e o lacre d)")]
        [Tooltip("A espátula, na posição de descanso do prefab.")]
        [SerializeField] private Transform _spatula;

        [Tooltip("Onde a espátula espera com a ponta na aba do envelope (HTML: n.next, (−0,19; 0,03; 0,04)).")]
        [SerializeField] private Transform _spatulaAtFlap;

        [Tooltip("O lacre, com a cor do remetente (HTML: GWdX.selo).")]
        [SerializeField] private Renderer _seal;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private MaterialPropertyBlock _sealBlock;
        private Vector3 _spatulaHome;
        private Quaternion _spatulaHomeTurn;

        public Hotspot Bundle => _bundle;

        public Transform Spatula => _spatula;

        /// <summary>A cor do lacre da carta fechada.</summary>
        public Color SealColor { get; private set; }

        private void Awake()
        {
            if (_spatula == null) return;
            _spatulaHome = _spatula.position;
            _spatulaHomeTurn = _spatula.rotation;
        }

        /// <summary>Pinta o lacre da carta fechada.</summary>
        public void ShowSeal(Color color)
        {
            SealColor = color;
            if (_seal == null) return;
            _sealBlock ??= new MaterialPropertyBlock();
            _sealBlock.SetColor(BaseColor, color);
            _seal.SetPropertyBlock(_sealBlock);
        }

        // A espátula troca de lugar por corte (decisão 6).
        private void PlaceSpatula(bool atFlap)
        {
            if (_spatula == null || _spatulaAtFlap == null) return;
            _spatula.SetPositionAndRotation(atFlap ? _spatulaAtFlap.position : _spatulaHome,
                atFlap ? _spatulaAtFlap.rotation : _spatulaHomeTurn);
        }

        [Header("Postal (HTML: S, 0,24 × 0,15 m)")]
        [Tooltip("O postal da Ada no centro: a frente para cima; virado (180° em x) mostra o verso.")]
        [SerializeField] private Hotspot _postcard;

        [Tooltip("Virar o postal (GWt a9b7b4b4).")]
        [SerializeField] private LocalizedString _flipVerb;

        [Tooltip("Guardar o postal (GWt edeb0d79).")]
        [SerializeField] private LocalizedString _keepPostcardVerb;

        [Tooltip("Pose da câmera para ler o verso (HTML: zoomRead \"postal\", pos (Ht.x, 3, Ht.z)).")]
        [SerializeField] private Transform _postcardView;

        [Tooltip("Meia altura vista no verso (HTML: camDef.ortho / 2 / zoom 3).")]
        [SerializeField] private float _postcardSize = 0.175f;

        public Hotspot Postcard => _postcard;

        public Transform PostcardView => _postcardView;

        public float PostcardSize => _postcardSize;

        /// <summary>Se o postal está virado, com o verso para cima (HTML: n.sub 2).</summary>
        public bool PostcardTurned { get; private set; }

        public Hotspot Plan => _plan;

        public Transform PlanView => _planView;

        public float PlanSize => _planSize;

        /// <summary>Se o papel junto da carta está na mesa.</summary>
        public bool AttachmentShown => _attachment != null && _attachment.activeSelf;

        /// <summary>A caixa de clique do papel junto da carta, que pertence ao hotspot da carta.</summary>
        public Collider AttachmentClick => _attachmentClick != null ? _attachmentClick.GetComponent<Collider>() : null;

        public int VisibleSheets { get; private set; }

        public Hotspot Letter => _letter;

        public Hotspot Paper => _paper;

        public Transform ReadView => _readView;

        public float ReadSize => _readSize;

        /// <summary>Mostra as primeiras <paramref name="sheets"/> folhas da pilha.</summary>
        public void ShowPile(int sheets)
        {
            VisibleSheets = Mathf.Clamp(sheets, 0, _pile.Length);
            for (var i = 0; i < _pile.Length; i++)
                if (_pile[i] != null) _pile[i].SetActive(i < VisibleSheets);
        }

        /// <summary>
        /// Mostra o item do centro: a carta fechada (pronta para abrir) ou a carta aberta, com o papel que vem junto
        /// quando <paramref name="attachment"/> e a planta quando <paramref name="plan"/>; nada sem item. O postal
        /// (<paramref name="item"/>) aparece no lugar da carta.
        /// </summary>
        public void ShowCentre(MailDeskStep step, MailKeepAction? keep = null, bool attachment = false, bool plan = false,
            MailDeskObject? item = null)
        {
            // O postal tem objeto próprio: a frente até virar, o verso depois (HTML: rt "Virar o postal", n.sub 1 → 2).
            var postcard = item == MailDeskObject.Postcard && step != MailDeskStep.Done;
            if (_postcard != null)
            {
                _postcard.gameObject.SetActive(postcard);
                PostcardTurned = postcard && step == MailDeskStep.Open;
                _postcard.transform.localEulerAngles = new Vector3(PostcardTurned ? 180 : 0, 0, 0);
                _postcard.SetVerb(PostcardTurned ? _keepPostcardVerb : _flipVerb);
            }
            // O maço fica na mesa até o banner fechar (HTML: g some no done1).
            var bundle = item == MailDeskObject.Bundle && step != MailDeskStep.Done;
            if (_bundle != null)
            {
                _bundle.gameObject.SetActive(bundle);
                _bundle.SetVerb(_pullVerb);
            }
            // Com o postal ou o maço, a carta, o papel e os anexos saem da mesa.
            if (postcard || bundle) step = MailDeskStep.Done;
            if (_paper != null && keep is { } k)
                _paper.SetVerb(k switch
                {
                    MailKeepAction.AcceptOrder => _acceptVerb,
                    MailKeepAction.GuardOrder => _guardVerb,
                    MailKeepAction.PutOnTheWall => _wallVerb,
                    _ => _readVerb,
                });
            if (_letter != null) _letter.gameObject.SetActive(step == MailDeskStep.Ready);
            PlaceSpatula(step == MailDeskStep.Ready);
            if (_paper != null) _paper.gameObject.SetActive(step == MailDeskStep.Open);
            if (_attachment != null) _attachment.SetActive(step == MailDeskStep.Open && attachment);
            if (_attachmentClick != null) _attachmentClick.SetActive(step == MailDeskStep.Open && attachment);
            if (_plan != null) _plan.gameObject.SetActive(step == MailDeskStep.Open && plan);
        }
    }
}
