using System.Collections.Generic;
using Glasswright.Core.House;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// A pilha de moedas dentro da lata (C01): liga as primeiras moedas conforme o saldo. As 18 moedas ficam no prefab
    /// da estação, nas posições do HTML (lataSync, CASA-04). A queda animada e o chacoalhar ficam fora (decisão 6).
    /// </summary>
    public sealed class CoinTinView : MonoBehaviour
    {
        [Tooltip("As moedas da pilha, na ordem do HTML (k = 0…17).")]
        [SerializeField] private GameObject[] _coins = new GameObject[0];

        public IReadOnlyList<GameObject> Coins => _coins;

        /// <summary>Quantas moedas estão à vista.</summary>
        public int Shown { get; private set; }

        public void Sync(int coins)
        {
            Shown = Mathf.Min(CoinTin.VisibleCoins(coins), _coins.Length);
            for (var k = 0; k < _coins.Length; k++)
                if (_coins[k] != null) _coins[k].SetActive(k < Shown);
        }
    }
}
