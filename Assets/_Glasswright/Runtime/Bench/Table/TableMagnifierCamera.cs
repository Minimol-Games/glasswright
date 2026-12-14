using Glasswright.Core.Bench.Table;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D08 · a imagem da lupa (F11; HTML: Cs, drawImage do canvas da mesa com l2 = 130 / 2,5 · 2): uma segunda câmera
    /// no prefab da mesa vê o mesmo mundo com a projeção da câmera da mesa ampliada 2,5 vezes em volta do ponteiro, e
    /// renderiza o quadrado de 260 px lógicos (vezes a densidade) numa textura que a UI recorta em círculo. Fica
    /// desligada enquanto a lupa não está à vista.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class TableMagnifierCamera : MonoBehaviour
    {
        [Tooltip("O rig da câmera da mesa: a projeção que a lupa amplia.")]
        [SerializeField] private TableCameraRig _rig;

        [Tooltip("A câmera da lupa, desligada no prefab; renderiza só na textura.")]
        [SerializeField] private Camera _camera;

        private RenderTexture _texture;
        private double2 _pointer;

        /// <summary>A textura da lupa, ou null com a lupa escondida.</summary>
        public Texture Texture => _camera != null && _camera.enabled ? _texture : null;

        /// <summary>
        /// Mostra a mesa aumentada em volta de <paramref name="pointer"/> (px da tela lógica); null desliga a câmera.
        /// </summary>
        public Texture Render(double2? pointer)
        {
            if (_camera == null || _rig == null || _rig.Camera == null) return null;
            if (pointer == null)
            {
                _camera.enabled = false;
                return null;
            }
            var size = Mathf.Max(8, Mathf.CeilToInt((float)(TableMagnifier.Radius * 2 * _rig.PixelRatio)));
            if (_texture == null || _texture.width != size)
            {
                Release();
                _texture = new RenderTexture(size, size, 24) { name = "TableMagnifier" };
                _texture.Create();
            }
            _camera.targetTexture = _texture;
            _camera.rect = new Rect(0, 0, 1, 1);
            _pointer = pointer.Value;
            _camera.enabled = true;
            Apply();
            return _texture;
        }

        // Depois do LateUpdate do rig (ordem 100): a projeção da mesa deste quadro.
        private void LateUpdate()
        {
            if (_camera != null && _camera.enabled) Apply();
        }

        private void Apply()
        {
            _camera.worldToCameraMatrix = Matrix4x4.identity;
            _camera.projectionMatrix = Zoom(_pointer) * _rig.Camera.projectionMatrix;
        }

        // HTML: o quadrado de 2 · 130 / 2,5 px em volta do ponteiro preenche a lupa. A projeção da mesa leva a tela
        // lógica a [−1, 1]; esta matriz leva o quadrado a [−1, 1], multiplicando o deslocamento pelo w da perspectiva.
        private static Matrix4x4 Zoom(double2 pointer)
        {
            var half = TableMagnifier.Radius / TableMagnifier.Zoom;
            var sx = (float)(TableLayout.ScreenWidth / 2 / half);
            var sy = (float)(TableLayout.ScreenHeight / 2 / half);
            var cx = (float)(pointer.x / (TableLayout.ScreenWidth / 2) - 1);
            var cy = (float)(1 - pointer.y / (TableLayout.ScreenHeight / 2));
            var m = Matrix4x4.identity;
            m[0, 0] = sx;
            m[0, 3] = -sx * cx;
            m[1, 1] = sy;
            m[1, 3] = -sy * cy;
            return m;
        }

        private void OnDisable()
        {
            if (_camera != null) _camera.enabled = false;
        }

        private void OnDestroy() => Release();

        private void Release()
        {
            if (_texture == null) return;
            if (_camera != null && _camera.targetTexture == _texture) _camera.targetTexture = null;
            _texture.Release();
            Destroy(_texture);
            _texture = null;
        }
    }
}
