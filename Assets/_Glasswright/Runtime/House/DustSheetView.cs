using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// O lençol que cobre uma estação no começo do jogo (C06; HTML: NV.makeSheets). O pano fica no prefab da estação,
    /// do tamanho da caixa de clique do HTML com folga, e a casa o mostra enquanto a estação está coberta no estado
    /// (de.sheets). A queda animada de 0,8 s (NV.pullSheet) é Juice, fora do porte (decisão 6).
    /// </summary>
    public sealed class DustSheetView : MonoBehaviour
    {
        [Tooltip("O pano (caixa com as dobras), filho da estação.")]
        [SerializeField] private GameObject _sheet;

        public bool Covered => _sheet != null && _sheet.activeSelf;

        public void Show(bool covered)
        {
            if (_sheet != null) _sheet.SetActive(covered);
        }
    }
}
