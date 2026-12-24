using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C09 · a fita de linho na cena: o estojo na ponta presa, a tira que estica e o gancho na ponta puxada
    /// (HTML: H.tape, H.tapeStrip, H.tapeHook e H.setTape). Corre no +x local.
    /// </summary>
    public sealed class MeasuringTapeView : MonoBehaviour
    {
        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        [Tooltip("A tira, com 1 m no +x local (HTML: H.tapeStrip).")]
        [SerializeField] private Transform _strip;

        [SerializeField] private Renderer _stripRenderer;

        [Tooltip("O gancho na ponta puxada (HTML: H.tapeHook).")]
        [SerializeField] private Transform _hook;

        [Tooltip("A caixa de clique, que acompanha a fita esticada.")]
        [SerializeField] private BoxCollider _box;

        [Tooltip("Repetições da textura por metro (HTML: repeat.x = d · 1,6).")]
        [SerializeField] private float _tilesPerMeter = 1.6f;

        [Tooltip("Folga da caixa de clique além das pontas, em metros.")]
        [SerializeField] private float _clickMargin = 0.12f;

        private MaterialPropertyBlock _block;

        /// <summary>Quanto a fita está esticada, em metros.</summary>
        public float Length { get; private set; }

        /// <summary>Põe a fita na linha da cota: a ponta presa, a direção e a inclinação (HTML: base(d) + tilt).</summary>
        public void Place(Vector3 localStart, float degrees)
        {
            transform.localPosition = localStart;
            transform.localRotation = Quaternion.Euler(0, 0, degrees);
        }

        /// <summary>Estica a fita (HTML: H.setTape).</summary>
        public void SetLength(float meters)
        {
            Length = meters;
            var d = Mathf.Max(meters, 0.001f);
            _strip.localScale = new Vector3(d, 1, 1);
            _hook.localPosition = new Vector3(meters, 0, 0);
            _block ??= new MaterialPropertyBlock();
            _block.SetVector(BaseMapSt, new Vector4(d * _tilesPerMeter, 1, 0, 0));
            _stripRenderer.SetPropertyBlock(_block);
            var size = _box.size;
            _box.center = new Vector3(meters / 2, 0, 0);
            _box.size = new Vector3(meters + 2 * _clickMargin, size.y, size.z);
        }
    }
}
