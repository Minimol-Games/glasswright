using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C01 · o gramofone visto da loja: o disco no prato tem o rótulo da cor do disco escolhido e gira enquanto toca.
    /// HTML: ge.tick, ge.gram.label e ge.gram.disc.
    /// </summary>
    public sealed class ShopGramophoneView : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Tooltip("O prato, que gira com o disco.")]
        [SerializeField] private Transform _platter;

        [Tooltip("O rótulo do disco no prato.")]
        [SerializeField] private Renderer _label;

        [Tooltip("A cor do rótulo de cada disco, na ordem do catálogo; o da casa é o 0 (HTML: la).")]
        [SerializeField] private Color[] _labels = new Color[0];

        [Tooltip("Graus por segundo do prato visto da loja (HTML: 6,5 rad/s).")]
        [SerializeField] private float _spin = 372.4f;

        public Transform Platter => _platter;

        public Renderer Label => _label;

        public bool Playing { get; private set; }

        /// <summary>Põe o disco no prato, girando ou parado.</summary>
        /// <param name="record">O índice do disco no catálogo; o da casa é o 0.</param>
        public void Show(int record, bool playing)
        {
            Playing = playing;
            var block = new MaterialPropertyBlock();
            _label.GetPropertyBlock(block);
            block.SetColor(BaseColor, _labels[record]);
            _label.SetPropertyBlock(block);
        }

        private void Update()
        {
            if (Playing) _platter.Rotate(0, _spin * Time.deltaTime, 0, Space.Self);
        }
    }
}
