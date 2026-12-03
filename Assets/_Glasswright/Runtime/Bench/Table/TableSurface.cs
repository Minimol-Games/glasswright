using System.Collections.Generic;
using Glasswright.Bench.Rendering;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D13 · o fundo da mesa (HTML: _desenharFundo) e o que fica deitado nele: a madeira do tampo, que acompanha a
    /// câmera, a luz do tampo (gwTampoLuz), o tabuleiro com a silhueta do vitral e as peças encaixadas (as camadas
    /// do desenhar: fio de luz, vidro, bloom e brilho). Um quad que cobre a tela lógica inteira, desenhado pelo shader
    /// TableSurface, que faz a conta do canvas nos bytes sRGB (como o HTML mistura). As texturas do vitral saem do
    /// <see cref="WindowArtRenderer"/> e são refeitas só quando mudam (vitral, qualidade, luz ou peças encaixadas).
    /// Depois da câmera (<see cref="TableCameraRig"/>) em cada quadro.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class TableSurface : MonoBehaviour
    {
        private static readonly int CamId = Shader.PropertyToID("_Cam");
        private static readonly int LightId = Shader.PropertyToID("_Light");
        private static readonly int SilMaskId = Shader.PropertyToID("_SilMask");
        private static readonly int SilHaloId = Shader.PropertyToID("_SilHalo");
        private static readonly int PlacedGlassId = Shader.PropertyToID("_PlacedGlass");
        private static readonly int PlacedGlowId = Shader.PropertyToID("_PlacedGlow");
        private static readonly int BloomId = Shader.PropertyToID("_Bloom");
        private static readonly int SilhouetteId = Shader.PropertyToID("_Silhouette");
        private static readonly int LayersId = Shader.PropertyToID("_Layers");
        private static readonly int SheenId = Shader.PropertyToID("_Sheen");
        private static readonly int Sheen2Id = Shader.PropertyToID("_Sheen2");

        // HTML: desenhar, alfa do fio de luz (,9 no movimento reduzido, senão ,82 + ,18 · sen(1,7 t)).
        private const double GlowReduced = .9, GlowBase = .82, GlowSwing = .18, GlowSpeed = 1.7;
        private const double MaxQuality = 4; // HTML: R.tetoMesa ?? 4

        [SerializeField] private TableCameraRig _rig;
        [SerializeField] private Renderer _surface;
        [SerializeField] private WindowArtStyle _style;

        [Tooltip("Mesa de luz acesa (HTML: mesa.luz).")]
        [SerializeField] private bool _lit = true;

        [Tooltip("Quanto a luz da mesa já acendeu, de 0 a 1, em passos de 0,05 (HTML: luzMesa).")]
        [SerializeField, Range(0, 1)] private float _tableLight = 1;

        [Tooltip("Silhueta do vitral no tabuleiro (HTML: mesa.silhueta; escondida na mesa Desafio). Provisório até " +
                 "as opções (E11).")]
        [SerializeField] private bool _silhouetteVisible = true;

        private MaterialPropertyBlock _props;
        private WindowArtRenderer _renderer;
        private readonly TableQuality _quality = new TableQuality();
        private readonly List<int> _placed = new List<int>();

        private StainedGlass _glass;
        private CutKind _cut;
        private IReadOnlyList<CutPiece> _pieces;
        private RenderTexture _mask, _halo, _front, _layerGlass, _layerGlow, _bloom;
        private bool _artDirty, _layersDirty;
        private bool _renderedLit;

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

        public bool SilhouetteVisible
        {
            get => _silhouetteVisible;
            set => _silhouetteVisible = value;
        }

        /// <summary>
        /// Qualidade fixa dos sprites (px por px da mesa), no lugar da escolhida pelo zoom (HTML: renderizar(q));
        /// null segue a câmera (HTML: qualidadeDesejada).
        /// </summary>
        public double? FixedQuality { get; set; }

        /// <summary>A qualidade em que as peças estão desenhadas (0 antes do primeiro desenho).</summary>
        public double Quality => _quality.Current;

        /// <summary>As peças encaixadas, na ordem em que encaixaram.</summary>
        public IReadOnlyList<int> Placed => _placed;

        /// <summary>O vitral na mesa; null sem vitral.</summary>
        public StainedGlass Glass => _glass;

        /// <summary>
        /// Põe na mesa o vitral <paramref name="glass"/> cortado em <paramref name="pieces"/> (corte
        /// <paramref name="cut"/>), sem nenhuma peça encaixada (HTML: new C7).
        /// </summary>
        public void Show(StainedGlass glass, CutKind cut, IReadOnlyList<CutPiece> pieces)
        {
            ReleaseArt();
            _glass = glass;
            _cut = cut;
            _pieces = pieces;
            _placed.Clear();
            _artDirty = true;
            _layersDirty = true;
        }

        /// <summary>Encaixa a peça <paramref name="index"/> (HTML: enc = true; entra na camada do vidro).</summary>
        public void Place(int index)
        {
            if (_pieces == null || index < 0 || index >= _pieces.Count || _placed.Contains(index)) return;
            _placed.Add(index);
            _layersDirty = true;
        }

        private void LateUpdate() => Apply(Time.unscaledDeltaTime);

        private void OnDestroy() => Release();

        /// <summary>Solta as texturas e o renderizador (a mesa fica sem vitral).</summary>
        public void Release()
        {
            ReleaseArt();
            _renderer?.Dispose();
            _renderer = null;
            _glass = null;
            _pieces = null;
            _placed.Clear();
        }

        /// <summary>
        /// Põe o quad sobre a tela lógica, refaz as texturas do vitral que mudaram e passa tudo ao shader.
        /// <paramref name="dt"/> conta a espera da qualidade nova (<see cref="TableQuality"/>).
        /// </summary>
        public void Apply(double dt = 0)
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
            ApplyGlass(dt);
            _surface.SetPropertyBlock(_props);
        }

        private void ApplyGlass(double dt)
        {
            if (_glass == null || _pieces == null || _style == null)
            {
                _props.SetVector(SilhouetteId, Vector4.zero);
                _props.SetVector(LayersId, Vector4.zero);
                return;
            }
            var cam = _rig.Model;
            var desired = FixedQuality ?? TableCamera.Quality(cam.Zoom, cam.TargetZoom, _rig.PixelRatio, MaxQuality);
            if (_quality.Update(desired, dt) || _renderedLit != _lit) _artDirty = true;
            Render();

            _props.SetTexture(SilMaskId, _mask);
            _props.SetTexture(SilHaloId, _halo);
            _props.SetVector(SilhouetteId, new Vector4(_silhouetteVisible ? 1 : 0, 0, 0, 0));
            if (_placed.Count == 0)
            {
                _props.SetVector(LayersId, Vector4.zero);
                return;
            }
            _props.SetTexture(PlacedGlassId, _layerGlass);
            _props.SetTexture(PlacedGlowId, _layerGlow);
            _props.SetTexture(BloomId, _bloom);
            var complete = _placed.Count == _pieces.Count;
            var glow = !_lit || complete ? 0
                : _rig.ReducedMotion ? GlowReduced
                : GlowBase + GlowSwing * math.sin(Time.unscaledTimeAsDouble * GlowSpeed);
            // O fator do vidro principal (FTQ_FATOR_VIDRO) fica em 1 até o catálogo trazer o vidro_principal.
            var bloom = _lit ? BoardBloom.Alpha(_tableLight, null, null) : 0;
            _props.SetVector(LayersId, new Vector4(1, (float)glow, (float)bloom, _lit ? 1 : 0));
            SetSheen(cam);
        }

        // HTML: gwBrilhoMesa; cada faixa vai como o deslocamento do centro dela na diagonal do tabuleiro.
        private void SetSheen(TableCamera cam)
        {
            var bands = SpecularBand.ForBoard(new SpecularBand.Camera(cam.Zoom, cam.X, cam.Y), TableLayout.Board);
            var board = TableLayout.Board;
            var center = board.xy + board.zw / 2;
            var offsets = new float[5];
            for (var i = 0; i < offsets.Length; i++) offsets[i] = 1e9f;
            var hw = 0.0;
            for (var i = 0; i < bands.Count && i < offsets.Length; i++)
            {
                hw = math.length(bands[i].End - bands[i].Start) / 2;
                offsets[i] = (float)(math.dot(bands[i].Start - center, new double2(1, 1)) * math.SQRT2_DBL / 2 + hw);
            }
            _props.SetVector(SheenId, new Vector4(offsets[0], offsets[1], offsets[2], offsets[3]));
            _props.SetVector(Sheen2Id, new Vector4(offsets[4], (float)math.max(hw, 1e-3), 0, 0));
        }

        private void Render()
        {
            _renderer ??= new WindowArtRenderer(_style);
            if (_mask == null)
            {
                _mask = _renderer.RenderSilhouetteMask(_glass, TableBoardQuality);
                _halo = _renderer.RenderSilhouetteHalo(_glass);
            }
            if (_artDirty)
            {
                Free(ref _front);
                _front = _renderer.RenderPieces(_glass, _cut, _pieces, _quality.Current, _lit);
                _renderedLit = _lit;
                _artDirty = false;
                _layersDirty = true;
            }
            if (!_layersDirty || _placed.Count == 0) return;
            Free(ref _layerGlass);
            Free(ref _layerGlow);
            Free(ref _bloom);
            _layerGlass = _renderer.RenderPlacedLayers(_front, _glass, _pieces, _placed, _quality.Current,
                out _layerGlow);
            _bloom = _renderer.RenderBloom(_layerGlass);
            _layersDirty = false;
        }

        /// <summary>Px por px da mesa do canvas do tabuleiro (as texturas Board_* têm q = 2).</summary>
        private const double TableBoardQuality = 2;

        private void ReleaseArt()
        {
            Free(ref _mask);
            Free(ref _halo);
            Free(ref _front);
            Free(ref _layerGlass);
            Free(ref _layerGlow);
            Free(ref _bloom);
            _artDirty = true;
            _layersDirty = true;
        }

        private static void Free(ref RenderTexture rt)
        {
            if (rt == null) return;
            rt.Release();
            if (Application.isPlaying) Destroy(rt);
            else DestroyImmediate(rt);
            rt = null;
        }
    }
}
