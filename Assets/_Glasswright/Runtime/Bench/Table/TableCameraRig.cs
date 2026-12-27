using Glasswright.Core.Bench.Table;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D13 · liga a câmera da mesa do Core (<see cref="TableCamera"/>) a uma Camera da Unity. O mundo da Unity é o
    /// mundo da mesa em px com o y para cima (y da Unity = −y da mesa); a projeção vem de
    /// <see cref="TableProjection"/>, com a mesa 3D incluída, e a tela lógica fica encaixada na janela com faixas
    /// (<see cref="TableViewport"/>). A cada quadro a câmera anda para o alvo (HTML: atualizar).
    /// </summary>
    public sealed class TableCameraRig : MonoBehaviour
    {
        private static readonly Matrix4x4 FlipY = Matrix4x4.Scale(new Vector3(1, -1, 1));

        [SerializeField] private Camera _camera;

        [Tooltip("Mesa 3D: o tampo inclinado 13° em perspectiva (HTML: GWTILT; desligada no baixo consumo e no " +
                 "movimento reduzido).")]
        [SerializeField] private bool _tilted = true;

        [Tooltip("Movimento reduzido: a câmera vai direto ao alvo e o tampo não se inclina. No jogo vale a opção (A10).")]
        [SerializeField] private bool _reducedMotion;

        [Tooltip("Zoom de casa, em que as peças espalhadas cabem na tela (HTML: zCasa).")]
        [SerializeField, Range(.3f, 2.5f)] private float _homeZoom = 1;

        private bool _lowPower;

        /// <summary>A câmera da mesa (zoom, translação e alvo).</summary>
        public TableCamera Model { get; } = new TableCamera();

        /// <summary>Onde a tela lógica está na janela no último quadro.</summary>
        public TableViewport Viewport { get; private set; } = TableViewport.Fit(TableLayout.ScreenWidth,
            TableLayout.ScreenHeight);

        public bool ReducedMotion
        {
            get => _reducedMotion;
            set
            {
                _reducedMotion = value;
                Model.Tilted = Tilts;
            }
        }

        /// <summary>H · o tampo não se inclina e a arte da mesa é feita a 1 px por px lógico, no máximo.</summary>
        public bool LowPower
        {
            get => _lowPower;
            set
            {
                _lowPower = value;
                Model.Tilted = Tilts;
            }
        }

        // HTML: GWTILT, want = !baixoConsumo && !movReduzido.
        private bool Tilts => _tilted && !_reducedMotion && !_lowPower;

        /// <summary>Pixels da tela por px lógico (HTML: R.pxr, até 1 no baixo consumo).</summary>
        public double PixelRatio => _lowPower ? System.Math.Min(1, Viewport.Scale) : Viewport.Scale;

        public Camera Camera => _camera;

        private void Awake()
        {
            Model.HomeZoom = _homeZoom;
            Model.Tilted = Tilts;
            Model.Center(true);
        }

        private void OnValidate()
        {
            Model.HomeZoom = _homeZoom;
            Model.Tilted = Tilts;
        }

        /// <summary>
        /// A mesa aberta: o zoom de casa e o da mesa grande (null fora dela), e a câmera vai direto ao centro (HTML:
        /// zCasa, zl, centralizar ao abrir).
        /// </summary>
        public void SetHome(double homeZoom, double? bigTableZoom)
        {
            _homeZoom = (float)homeZoom;
            Model.HomeZoom = homeZoom;
            Model.BigTableZoom = bigTableZoom;
            Model.Center(true);
        }

        private void LateUpdate()
        {
            Model.Tilted = Tilts;
            Model.Update(Time.unscaledDeltaTime, _reducedMotion);
            var target = _camera != null ? _camera.targetTexture : null;
            Apply(target != null ? target.width : Screen.width, target != null ? target.height : Screen.height);
        }

        /// <summary>
        /// Leva a câmera da mesa à Camera para uma saída de <paramref name="width"/> × <paramref name="height"/> px
        /// (a janela, ou a textura de destino).
        /// </summary>
        public void Apply(int width, int height)
        {
            Viewport = TableViewport.Fit(width, height);
            if (_camera == null) return;
            var r = Viewport.Rect;
            _camera.rect = new Rect((float)r.x, (float)r.y, (float)r.z, (float)r.w);
            _camera.worldToCameraMatrix = Matrix4x4.identity;
            _camera.projectionMatrix = ToMatrix(TableProjection.WorldToClip(Model)) * FlipY;
        }

        /// <summary>Do pixel da janela (y para cima) ao ponto da tela lógica da mesa.</summary>
        public double2 ToLogical(Vector2 pixel) => Viewport.ToLogical(new double2(pixel.x, pixel.y));

        private static Matrix4x4 ToMatrix(double4x4 m)
        {
            var r = new Matrix4x4();
            for (var row = 0; row < 4; row++)
            for (var col = 0; col < 4; col++)
                r[row, col] = (float)m[col][row];
            return r;
        }
    }
}
