using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C11 · a mesa do correio (V03): a pilha de cartas do canto. Quantas folhas aparecem vem do Core
    /// (<see cref="Glasswright.Core.House.MailDesk.PileSheets"/>). HTML: correio n.pile e n.refreshPile.
    /// </summary>
    public sealed class MailDeskView : MonoBehaviour
    {
        [Tooltip("As folhas da pilha, de baixo para cima (HTML: n.pile, 4 folhas).")]
        [SerializeField] private GameObject[] _pile = new GameObject[0];

        public int VisibleSheets { get; private set; }

        /// <summary>Mostra as primeiras <paramref name="sheets"/> folhas da pilha.</summary>
        public void ShowPile(int sheets)
        {
            VisibleSheets = Mathf.Clamp(sheets, 0, _pile.Length);
            for (var i = 0; i < _pile.Length; i++)
                if (_pile[i] != null) _pile[i].SetActive(i < VisibleSheets);
        }
    }
}
