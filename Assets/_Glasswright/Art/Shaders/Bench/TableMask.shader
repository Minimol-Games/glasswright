// D13 · máscaras da silhueta na mesa (HTML: silPath em _desenharTabuleiro e _sombrasTabuleiro). Coverage marca a
// cobertura de uma malha num canal só (R: o preenchimento; G: o traço tracejado; com MSAA o resolve dá a cobertura
// antisserrilhada) ou em todos. Blur desfoca o canal R da fonte numa direção (o shadowBlur do halo) e grava em todos
// os canais ou só no G. O ColorMask é estado do passe (não vem por MaterialPropertyBlock), daí um passe por canal.
// Vértices em px do canvas, como na arte (WindowArtCommon.hlsl).
Shader "Glasswright/Bench/TableMask"
{
    Properties
    {
        _Sigma ("Desvio padrão do desfoque (px)", Float) = 1
        _Direction ("Direção do desfoque", Vector) = (1, 0, 0, 0)
    }

    HLSLINCLUDE
    #include "WindowArtCommon.hlsl"

    TEXTURE2D(_MaskSource);
    float4 _MaskSourceSize; // largura e altura da fonte

    CBUFFER_START(UnityPerMaterial)
    float _Sigma;
    float4 _Direction;
    CBUFFER_END

    // O canal R do pixel p do canvas da fonte; fora dela é 0 (o canvas é transparente fora).
    float LoadR(int2 p)
    {
        int2 size = int2(_MaskSourceSize.xy);
        if (any(p < 0) || any(p >= size)) return 0;
        return LOAD_TEXTURE2D(_MaskSource, int2(p.x, size.y - 1 - p.y)).r;
    }

    float4 CoverageFrag(Varyings i) : SV_Target { return 1; }

    // HTML: shadowBlur = 2σ; gaussiana de raio 3σ.
    float4 BlurFrag(Varyings i) : SV_Target
    {
        int2 p = int2(floor(i.canvasPos));
        int2 d = int2(_Direction.xy);
        int r = (int)ceil(_Sigma * 3);
        float sum = 0, total = 0;
        for (int j = -r; j <= r; j++)
        {
            float w = exp(-(j * j) / (2 * _Sigma * _Sigma));
            sum += LoadR(p + d * j) * w;
            total += w;
        }
        return sum / total;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always Blend One Zero

        Pass
        {
            Name "CoverageR"
            ColorMask R
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment CoverageFrag
            ENDHLSL
        }

        Pass
        {
            Name "CoverageG"
            ColorMask G
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment CoverageFrag
            ENDHLSL
        }

        Pass
        {
            Name "CoverageAll"
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment CoverageFrag
            ENDHLSL
        }

        Pass
        {
            Name "Blur"
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment BlurFrag
            ENDHLSL
        }

        Pass
        {
            Name "BlurG"
            ColorMask G
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment BlurFrag
            ENDHLSL
        }

        Pass
        {
            Name "CoverageB"
            ColorMask B
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment CoverageFrag
            ENDHLSL
        }
    }
}
