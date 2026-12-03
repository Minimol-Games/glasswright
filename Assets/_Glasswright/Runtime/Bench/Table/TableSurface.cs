using Glasswright.Core.Bench.Table;
using UnityEngine;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D13 · o fundo da mesa (HTML: _desenharFundo): a madeira do tampo, que acompanha a câmera, a luz do tampo
    /// (gwTampoLuz) e o tabuleiro. Um quad que cobre a tela lógica inteira, desenhado pelo shader TableSurface, que
    /// faz a conta do canvas nos bytes sRGB (como o HTML mistura). Depois da câmera (<see cref="TableCameraRig"/>) em
    /// cada quadro.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class TableSurface : MonoBehaviour
    {
        private static readonly int CamId = Shader.PropertyToID("_Cam");
        private static readonly int LightId = Shader.PropertyToID("_Light");

        [SerializeField] private TableCameraRig _rig;
        [SerializeField] private Renderer _surface;

        [Tooltip("Mesa de luz acesa (HTML: mesa.luz).")]
        [SerializeField] private bool _lit = true;

        [Tooltip("Quanto a luz da mesa já acendeu, de 0 a 1, em passos de 0,05 (HTML: luzMesa).")]
        [SerializeField, Range(0, 1)] private float _tableLight = 1;

        private MaterialPropertyBlock _props;

        public bool Lit
        {
            get => _lit;
            set => _lit = value;
        }

        public float TableLight
        {
            get => _tableLight;
            set => _tableLight = Mathf.Clamp01(value);
        }

        private void LateUpdate() => Apply();

        /// <summary>Põe o quad sobre a tela lógica e passa a câmera e a luz ao shader.</summary>
        public void Apply()
        {
            if (_rig == null || _surface == null) return;
            var cam = _rig.Model;
            double z = cam.Zoom, w = TableLayout.ScreenWidth, h = TableLayout.ScreenHeight;
            // A tela lógica no mundo da mesa (y para cima na Unity).
            var t = _surface.transform;
            t.position = new Vector3((float)((w / 2 - cam.X) / z), (float)(-(h / 2 - cam.Y) / z), 0);
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3((float)(w / z), (float)(h / z), 1);

            _props ??= new MaterialPropertyBlock();
            _surface.GetPropertyBlock(_props);
            _props.SetVector(CamId, new Vector4((float)z, (float)cam.X, (float)cam.Y, (float)_rig.PixelRatio));
            // HTML: luzMesa arredondada a 0,05 (Math.round(luzMesa · 20) / 20).
            var light = Mathf.Floor(_tableLight * 20 + .5f) / 20;
            _props.SetVector(LightId, new Vector4(_lit ? 1 : 0, light, 0, 0));
            _surface.SetPropertyBlock(_props);
        }
    }
}
