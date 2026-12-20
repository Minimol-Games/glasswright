using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Glasswright.LookDev
{
    /// <summary>
    /// M04 (estudo de look) · injeta o <see cref="GwCompositorPass"/> nas câmeras filhas deste objeto
    /// (as câmeras de estudo da Room_Shop_LookDev). Não altera o renderer nem o pipeline asset compartilhados:
    /// o pass é enfileirado por câmera em beginCameraRendering. Parâmetros no Volume (<see cref="GwCompositorVolume"/>).
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class GwLookDevCompositor : MonoBehaviour
    {
        [SerializeField] private Shader _shader;
        [SerializeField, Tooltip("LUT 3D do AgX · Medium High Contrast gerado pelo Blender (b35_lut_agx.py).")]
        private Texture3D _agxLut;
        [SerializeField, Tooltip("Shaders ocultos usados no fim do compositor; a referência garante que entrem na build.")]
        private Shader _aaShader, _highlightShader;

        private Material _material;
        private GwCompositorPass _pass;

#if UNITY_EDITOR || UNITY_STANDALONE
        // C01 · somente na loja de estudo em Play Mode. Não serializar a câmera da casa.
        private Camera _game, _reference;
        private bool _physical;
        private float _fov, _focal;
        private Vector2 _sensor, _shift;
        private Camera.GateFitMode _gate;

        private void LateUpdate()
        {
            // Também nas variantes de estudo (House_LookDev_Pell, House_LookDev_Realce…), M06.5/M06.6.
            if (!Application.isPlaying || !gameObject.scene.name.StartsWith("House_LookDev")) return;
            if (!_reference) _reference = transform.Find("Cam_REF01_Jogo18")?.GetComponent<Camera>();
            var main = Camera.main;
            if (!_reference || !main || main.gameObject.scene != gameObject.scene ||
                Vector3.Distance(main.transform.position, _reference.transform.position) > 0.01f)
            {
                RestoreCamera();
                return;
            }
            if (_game == main) return;
            RestoreCamera();
            _game = main;
            _physical = main.usePhysicalProperties;
            _sensor = main.sensorSize;
            _shift = main.lensShift;
            _focal = main.focalLength;
            _fov = main.fieldOfView;
            _gate = main.gateFit;
            main.usePhysicalProperties = true;
            main.sensorSize = _reference.sensorSize;
            main.gateFit = _reference.gateFit;
            main.focalLength = _reference.focalLength;
            main.lensShift = _reference.lensShift;
        }

        private void RestoreCamera()
        {
            if (!_game) return;
            _game.sensorSize = _sensor;
            _game.lensShift = _shift;
            _game.focalLength = _focal;
            _game.gateFit = _gate;
            _game.usePhysicalProperties = _physical;
            if (!_physical) _game.fieldOfView = _fov;
            _game = null;
        }
#endif

        private void OnEnable()
        {
            GwAaRender.ShaderOverride = _aaShader;
            GwHighlightRender.ShaderOverride = _highlightShader;
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }

        private void OnDisable()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            RestoreCamera();
#endif
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            _pass = null;
            if (_material != null) CoreUtils.Destroy(_material);
            _material = null;
        }

        private void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (_shader == null || cam == null) return;
            bool preview = cam.transform.IsChildOf(transform);
#if UNITY_EDITOR || UNITY_STANDALONE
            preview |= cam == _game;
#endif
            if (!preview) return;
            if (_material == null)
            {
                _material = CoreUtils.CreateEngineMaterial(_shader);
                _pass = new GwCompositorPass(_material, _agxLut);
            }
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null && data.scriptableRenderer != null) data.scriptableRenderer.EnqueuePass(_pass);
        }
    }
}
