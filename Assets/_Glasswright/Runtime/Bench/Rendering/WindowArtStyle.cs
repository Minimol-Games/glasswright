using UnityEngine;

namespace Glasswright.Bench.Rendering
{
    /// <summary>
    /// D13 · o que o <see cref="WindowArtRenderer"/> usa para desenhar a arte do vitral: os shaders e as seis
    /// texturas de padrão extraídas do HTML (Art/Textures/Html/Bench). Configurado no Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "Glasswright/Bench/Window Art Style", fileName = "WindowArtStyle")]
    public sealed class WindowArtStyle : ScriptableObject
    {
        [SerializeField] private Shader _paintShader;
        [SerializeField] private Shader _glassShader;
        [Tooltip("Verso das peças (HTML: f9).")]
        [SerializeField] private Shader _backShader;
        [Tooltip("Sombra, relevo e luz das peças e bloom da mesa (HTML: ct, gwSombraC, gwSilueta, lt, Hc, ftq_bloom).")]
        [SerializeField] private Shader _effectShader;
        [Tooltip("Máscaras da silhueta na mesa: preenchimento, traço tracejado e halo (HTML: silPath, _sombrasTabuleiro).")]
        [SerializeField] private Shader _tableMaskShader;
        [Tooltip("Peças soltas da mesa: sombra, espessura, relevo, verso e brilho (HTML: _desenharPeca, ftq_mix).")]
        [SerializeField] private Shader _tableSpritesShader;

        [Header("Padrões do vidro (HTML: bi, zi, xi, vi, Ai, yi)")]
        [SerializeField] private Texture2D _opalescentClouds;
        [SerializeField] private Texture2D _opalescentStreaks;
        [SerializeField] private Texture2D _hammered;
        [SerializeField] private Texture2D _paintedHatch;
        [SerializeField] private Texture2D _cathedral;
        [SerializeField] private Texture2D _softLight;

        [Header("Qualidade")]
        [Tooltip("Amostras de MSAA do desenho (o canvas do HTML tem antisserrilhado).")]
        [SerializeField] private int _msaaSamples = 4;

        [Tooltip("Erro máximo, em px da arte, dos discos que formam as junções e pontas redondas.")]
        [SerializeField] private float _maxChordError = .1f;

        public Shader PaintShader => _paintShader;
        public Shader GlassShader => _glassShader;
        public Shader BackShader => _backShader;
        public Shader EffectShader => _effectShader;
        public Shader TableMaskShader => _tableMaskShader;
        public Shader TableSpritesShader => _tableSpritesShader;
        public Texture2D OpalescentClouds => _opalescentClouds;
        public Texture2D OpalescentStreaks => _opalescentStreaks;
        public Texture2D Hammered => _hammered;
        public Texture2D PaintedHatch => _paintedHatch;
        public Texture2D Cathedral => _cathedral;
        public Texture2D SoftLight => _softLight;
        public int MsaaSamples => _msaaSamples;
        public float MaxChordError => _maxChordError;
    }
}
