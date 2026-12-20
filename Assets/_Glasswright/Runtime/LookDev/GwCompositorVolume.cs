using UnityEngine;
using UnityEngine.Rendering;

namespace Glasswright.LookDev
{
    /// <summary>
    /// M04 (estudo de look) · parâmetros do compositor "Contorno • gravura" do Blender
    /// (GlassWright_33_Guache.blend, cena "04 • Jogo"). Valores padrão = valores do Blender.
    /// Lido pelo <see cref="GwCompositorPass"/> só nas câmeras com <see cref="GwLookDevCompositor"/>.
    /// </summary>
    [System.Serializable, VolumeComponentMenu("Glasswright/LookDev/Compositor do Blender")]
    public sealed class GwCompositorVolume : VolumeComponent
    {
        [Header("Geral")]
        public BoolParameter ativo = new BoolParameter(true);

        [Header("Contorno • sépia (silhuetas e quinas)")]
        public BoolParameter contornoAtivo = new BoolParameter(true);
        public FloatParameter limiarProfundidade = new FloatParameter(0.042f);
        public FloatParameter pesoSilhuetas = new FloatParameter(5.2f);
        public FloatParameter limiarNormais = new FloatParameter(0.79f);
        public FloatParameter pesoQuinas = new FloatParameter(0.155f);
        public FloatParameter limiteQuinas = new FloatParameter(0.56f);
        public FloatParameter forcaTraco = new FloatParameter(0.61f);
        public FloatParameter hpPesoPorPeca = new FloatParameter(1.66f);
        public ColorParameter corSepia = new ColorParameter(new Color(0.192f, 0.072f, 0.043f), false, false, true);

        [Header("HP (AOV HP_Tinta)")]
        public ColorParameter luzDeManha = new ColorParameter(new Color(0.045f, 0.125f, 0.26f), false, false, true);
        public ColorParameter tintaDeNoz = new ColorParameter(new Color(0.34f, 0.22f, 0.15f), false, false, true);

        [Header("Bloom • vitrais")]
        public BoolParameter bloomAtivo = new BoolParameter(true);
        public FloatParameter bloomLimiar = new FloatParameter(1.015f);
        public FloatParameter bloomSuavidade = new FloatParameter(0.56f);
        public FloatParameter bloomMaximo = new FloatParameter(5.5f);
        public FloatParameter bloomForca = new FloatParameter(0.385f);
        public FloatParameter bloomSaturacao = new FloatParameter(1.11f);
        public ClampedFloatParameter bloomTamanho = new ClampedFloatParameter(0.65f, 0f, 1f);
        public ColorParameter bloomTinta = new ColorParameter(new Color(1f, 0.855f, 0.629f), false, false, true);

        [Header("Traço a nanquim")]
        public BoolParameter tracoAtivo = new BoolParameter(true);
        [Tooltip("M08 · nanquim com número fixo de amostras (custo constante com a resolução). Desligado = referência da M05.")]
        public BoolParameter tracoAmostrasFixas = new BoolParameter(false);

        [Header("Antisserrilhado (FXAA de estudo)")]
        public BoolParameter aaAtivo = new BoolParameter(true);
        public ClampedFloatParameter aaLimiar = new ClampedFloatParameter(0.125f, 0.03f, 0.35f);
        public ClampedFloatParameter aaSubpixel = new ClampedFloatParameter(0.6f, 0f, 1f);
        public FloatParameter tracoIntensidade = new FloatParameter(0.89f);
        public ColorParameter corNanquim = new ColorParameter(new Color(0.062f, 0.028f, 0.015f), false, false, true);

        [Header("Massas de sombra")]
        public BoolParameter sombraAtiva = new BoolParameter(true);
        public FloatParameter sombraFaixaA = new FloatParameter(-3.15f);
        public FloatParameter sombraFaixaB = new FloatParameter(1.04f);
        public FloatParameter sombraMistura = new FloatParameter(0.72f);
        public ColorParameter sombraCor = new ColorParameter(new Color(0.8f, 0.77f, 0.95f), false, false, true);
        public ColorParameter sombraAmeixa = new ColorParameter(new Color(0.004f, 0.0013f, 0.008f), false, false, true);

        [Header("Névoa")]
        public BoolParameter nevoaAtiva = new BoolParameter(true);
        public FloatParameter nevoaInicio = new FloatParameter(1.58f);
        public FloatParameter nevoaAlcance = new FloatParameter(7.28f);
        public FloatParameter nevoaForca = new FloatParameter(0.067f);
        public ColorParameter nevoaCor = new ColorParameter(new Color(0.462f, 0.262f, 0.138f), false, false, true);

        [Header("Cor (view transform do Blender)")]
        public FloatParameter exposicao = new FloatParameter(0.22f);
        public BoolParameter agx = new BoolParameter(true);

        [Header("Escala")]
        [Tooltip("Altura de referência em pixels para os raios do traço (render do Blender: 1224).")]
        public FloatParameter alturaReferencia = new FloatParameter(1224f);
    }
}
