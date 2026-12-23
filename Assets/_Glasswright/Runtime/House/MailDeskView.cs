using Glasswright.Core.House;
using Glasswright.Framework.Picking;
using UnityEngine;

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

        [Tooltip("Pose da câmera para ler a carta (HTML: zoomRead \"carta\", pos (0,06; 3; −0,02)).")]
        [SerializeField] private Transform _readView;

        [Tooltip("Meia altura vista ao ler (HTML: camDef.ortho / 2 / zoom 1,62).")]
        [SerializeField] private float _readSize = 0.324f;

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

        /// <summary>Mostra o item do centro: a carta fechada (pronta para abrir) ou a carta aberta; nada sem item.</summary>
        public void ShowCentre(MailDeskStep step)
        {
            if (_letter != null) _letter.gameObject.SetActive(step == MailDeskStep.Ready);
            if (_paper != null) _paper.gameObject.SetActive(step == MailDeskStep.Open);
        }
    }
}
