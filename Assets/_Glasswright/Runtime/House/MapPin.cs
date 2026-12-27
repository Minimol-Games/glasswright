using Glasswright.Framework.Picking;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// Um alfinete do mapa de Merrowby: o destino, o hotspot que se clica e o halo que acende quando há o que fazer lá.
    /// HTML: ln("mapa"), Sf (id, x, z) e o grupo de cada alfinete (cabeça de latão, etiqueta, halo ko(0.11)).
    /// </summary>
    public sealed class MapPin : MonoBehaviour
    {
        [Tooltip("Destino, o mesmo id do HTML: casa, forn, E01, E02 ou E05.")]
        [SerializeField] private string _id;

        [Tooltip("O que se clica: o alfinete e a casa desenhada (HTML: rt com obj = o grupo do alfinete).")]
        [SerializeField] private Hotspot _hotspot;

        [Tooltip("O halo âmbar do destino pendente (HTML: l.halo).")]
        [SerializeField] private GameObject _halo;

        [Tooltip("A cabeça do alfinete (HTML: l.head).")]
        [SerializeField] private Renderer _head;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public string Id => _id;
        public Hotspot Hotspot => _hotspot;

        /// <summary>Mostra ou esconde o alfinete (HTML: l.g.visible).</summary>
        public void Show(bool on) => gameObject.SetActive(on);

        /// <summary>Acende o halo (HTML: l.halo.visible).</summary>
        public void Light(bool on)
        {
            if (_halo != null) _halo.SetActive(on);
        }

        /// <summary>A cor da cabeça (HTML: l.head.material.color); null volta ao latão do material.</summary>
        public void Tint(Color? color)
        {
            HeadColor = color;
            if (_head == null) return;
            if (color == null)
            {
                _head.SetPropertyBlock(null);
                return;
            }
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, color.Value);
            _head.SetPropertyBlock(block);
        }

        /// <summary>A cor posta na cabeça, ou null no latão do material.</summary>
        public Color? HeadColor { get; private set; }

        public bool Lit => _halo != null && _halo.activeSelf;
    }
}
