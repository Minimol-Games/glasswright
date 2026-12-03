using Glasswright.Framework.Content;
using UnityEngine;

namespace Glasswright.Bench.Rendering
{
    /// <summary>
    /// D13 · mostra a arte de um vitral num Renderer (um quad com o shader WindowArtDisplay), para a cena de teste da
    /// arte (Sandbox_WindowArt). Desenha ao iniciar e de novo quando um campo muda no Inspector durante o Play.
    /// </summary>
    public sealed class WindowArtPreview : MonoBehaviour
    {
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        [SerializeField] private StainedGlassCatalog _catalog;
        [SerializeField] private WindowArtStyle _style;
        [SerializeField] private Renderer _target;

        [Tooltip("Id do vitral no HTML: V01–V10, B01, B02.")]
        [SerializeField] private string _windowId = "V01";

        [Tooltip("Mesa de luz acesa (sprite lit) ou apagada (unlit).")]
        [SerializeField] private bool _lit = true;

        [Tooltip("Lado maior da arte em px (a referência do HTML em ../Ref/bench-art tem 1520).")]
        [SerializeField] private int _maxSide = 1520;

        private WindowArtRenderer _renderer;
        private RenderTexture _art;
        private MaterialPropertyBlock _props;
        private bool _dirty;

        /// <summary>A arte desenhada agora (para comparar com a referência).</summary>
        public RenderTexture Art => _art;

        private void Start() => Redraw();

        private void OnValidate() => _dirty = true;

        private void Update()
        {
            if (!_dirty) return;
            _dirty = false;
            Redraw();
        }

        private void OnDestroy()
        {
            Release();
            _renderer?.Dispose();
        }

        /// <summary>Desenha de novo a arte do vitral escolhido.</summary>
        public void Redraw()
        {
            if (_catalog == null || _style == null || _target == null) return;
            _renderer ??= new WindowArtRenderer(_style);
            var glass = _catalog.Get(_windowId);
            Release();
            _art = _renderer.Render(glass, _maxSide / System.Math.Max(glass.Width, glass.Height), _lit);
            _props ??= new MaterialPropertyBlock();
            _target.GetPropertyBlock(_props);
            _props.SetTexture(MainTexId, _art);
            _target.SetPropertyBlock(_props);
            // O quad segue a proporção do vitral, com altura 1.
            var t = _target.transform;
            t.localScale = new Vector3((float)(glass.Width / glass.Height), 1, 1);
        }

        private void Release()
        {
            if (_art == null) return;
            _art.Release();
            Destroy(_art);
            _art = null;
        }
    }
}
