using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// A foto de 1889 na parede da loja (C01; HTML: ge.st foto). Virar o retrato troca a frente pelo verso (HTML:
    /// GWfotoVirar, NV.fotoVerso, que não vai no save).
    /// </summary>
    public sealed class PhotoView : MonoBehaviour
    {
        [Tooltip("A frente do retrato (HTML: GW94fotoDraw).")]
        [SerializeField] private GameObject _front;

        [Tooltip("O verso, com a letra da Ada (HTML: GWfotoVerso, fundo #e2d6b8).")]
        [SerializeField] private GameObject _back;

        /// <summary>O verso está à mostra.</summary>
        public bool Flipped { get; private set; }

        private void Awake() => Apply();

        /// <summary>Vira o retrato. Sem tween: a casa corta entre os estados (decisão 6).</summary>
        public void Flip()
        {
            Flipped = !Flipped;
            Apply();
        }

        private void Apply()
        {
            if (_front != null) _front.SetActive(!Flipped);
            if (_back != null) _back.SetActive(Flipped);
        }
    }
}
