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

        [Tooltip("A carta fechada no centro, com o lacre (HTML: l). Também leva o maço e o postal até eles terem objeto.")]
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
        /// quando <paramref name="attachment"/> e a planta quando <paramref name="plan"/>; nada sem item.
        /// </summary>
        public void ShowCentre(MailDeskStep step, MailKeepAction? keep = null, bool attachment = false, bool plan = false)
        {
            if (_paper != null && keep is { } k)
                _paper.SetVerb(k switch
                {
                    MailKeepAction.AcceptOrder => _acceptVerb,
                    MailKeepAction.GuardOrder => _guardVerb,
                    MailKeepAction.PutOnTheWall => _wallVerb,
                    _ => _readVerb,
                });
            if (_letter != null) _letter.gameObject.SetActive(step == MailDeskStep.Ready);
            if (_paper != null) _paper.gameObject.SetActive(step == MailDeskStep.Open);
            if (_attachment != null) _attachment.SetActive(step == MailDeskStep.Open && attachment);
            if (_attachmentClick != null) _attachmentClick.SetActive(step == MailDeskStep.Open && attachment);
            if (_plan != null) _plan.gameObject.SetActive(step == MailDeskStep.Open && plan);
        }
    }
}
