using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C10 · um painel do vitral: mostra a faixa dele na arte, com o chumbo na emenda. O pivô é o pé do painel, no meio
    /// da largura. HTML: Go(n), regoPanel e j2(n).
    /// </summary>
    public sealed class WindowPanelView : MonoBehaviour
    {
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int RowsId = Shader.PropertyToID("_Rows");
        private static readonly int SeamsId = Shader.PropertyToID("_Seams");
        private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");

        // HTML: j2, lineWidth = 0,025 da largura, com metade fora da folha.
        private const float SeamOfWidth = 0.0125f;

        [Tooltip("O vidro: um quad de 1 × 1 m com o pé no pivô.")]
        [SerializeField] private Renderer _glass;

        [Tooltip("A caixa do clique, do tamanho do painel.")]
        [SerializeField] private BoxCollider _box;

        private MaterialPropertyBlock _props;

        /// <summary>O tamanho e a faixa do painel <paramref name="index"/> de <paramref name="count"/> na arte.</summary>
        public void Set(Texture art, int index, int count, float width, float height)
        {
            _glass.transform.localScale = new Vector3(width, height, 1);
            _glass.transform.localPosition = new Vector3(0, height / 2, 0);
            _box.size = new Vector3(width, height, 0.04f);
            _box.center = new Vector3(0, height / 2, 0);
            Props();
            if (art != null) _props.SetTexture(MainTexId, art);
            _props.SetVector(RowsId, new Vector4((float)index / count, (index + 1f) / count));
            var seam = SeamOfWidth * width / height;
            _props.SetVector(SeamsId, new Vector4(index > 0 ? seam : 0, index < count - 1 ? seam : 0));
            _glass.SetPropertyBlock(_props);
        }

        /// <summary>Quanta claridade passa pelo vidro: 0,2 com o pano atrás (HTML: st(0.2, n.pane, e)).</summary>
        public void SetBrightness(float value)
        {
            Props();
            _props.SetFloat(BrightnessId, value);
            _glass.SetPropertyBlock(_props);
        }

        private void Props()
        {
            _props ??= new MaterialPropertyBlock();
            _glass.GetPropertyBlock(_props);
        }
    }
}
