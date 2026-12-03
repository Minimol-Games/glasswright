// D13 · verso das peças de vidro (HTML: bancada f9), sobre a arte recortada das peças (WindowArtRenderer.RenderPieces).
// Para um grupo de peças afastadas (PieceBackBatches): copia cada peça sozinha (o recorte dela, com antisserrilhado),
// desfoca com uma gaussiana separável e compõe o verso, recortado de novo pela peça. Leitura por pixel (LOAD), sempre
// em texturas do tamanho da arte, então a posição do fragmento é a mesma em todas.
Shader "Glasswright/Bench/WindowArtBack"
{
    Properties
    {
        _Sigma ("Blur sigma (px)", Float) = 1
        _Direction ("Blur direction", Vector) = (1, 0, 0, 0)
        _Origin ("Sprite origin (px of the art)", Vector) = (0, 0, 0, 0)
    }

    HLSLINCLUDE
    #include "WindowArtCommon.hlsl"

    TEXTURE2D(_BackSource);
    TEXTURE2D(_BackNoise);
    float4 _BackSource_TexelSize;

    CBUFFER_START(UnityPerMaterial)
    float _Sigma;
    float4 _Direction, _Origin;
    CBUFFER_END

    float4 Load(int2 p)
    {
        if (any(p < 0) || any(p >= int2(_BackSource_TexelSize.zw))) return 0; // fora do canvas: transparente
        return LOAD_TEXTURE2D(_BackSource, p);
    }

    // 0: a arte da peça, sem as vizinhas, pré-multiplicada (o canvas desfoca a cor pré-multiplicada, e assim o
    // resolve do MSAA na borda da peça também fica certo).
    float4 CopyFrag(Varyings i) : SV_Target
    {
        float4 c = Load(int2(i.positionCS.xy));
        return float4(c.rgb * c.a, c.a);
    }

    // 1: gaussiana em uma direção (HTML: filter blur(Npx), N = desvio padrão), raio 3σ, na cor pré-multiplicada.
    float4 BlurFrag(Varyings i) : SV_Target
    {
        int2 p = int2(i.positionCS.xy);
        int2 d = int2(_Direction.xy);
        int r = (int)ceil(_Sigma * 3);
        float4 sum = 0;
        float total = 0;
        for (int j = -r; j <= r; j++)
        {
            float w = exp(-(j * j) / (2 * _Sigma * _Sigma));
            sum += Load(p + d * j) * w;
            total += w;
        }
        return sum / total; // continua pré-multiplicada

    }

    // 2: o verso. Sobre a arte desfocada (alfa ab), em source-atop: véu escuro rgba(16,12,22,.36), véu claro
    // rgba(232,228,238,.16) e o grão (qn) repetido a partir do canto do sprite; o destination-in com o sprite é o
    // próprio recorte da peça.
    float4 CompositeFrag(Varyings i) : SV_Target
    {
        float4 b = Load(int2(i.positionCS.xy));
        b.rgb = b.a > 0 ? b.rgb / b.a : 0;
        float3 c = Over(b.rgb, float4(16, 12, 22, 0.36 * 255) / 255);
        c = Over(c, float4(232, 228, 238, 0.16 * 255) / 255);
        int2 n = int2(floor(i.canvasPos - _Origin.xy)) % 96;
        n = (n + 96) % 96;
        float4 g = LOAD_TEXTURE2D(_BackNoise, n);
        c = Over(c, float4(g.rrr, g.a));
        return float4(c, b.a);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest Always Blend One Zero

        Pass
        {
            Name "Copy"
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment CopyFrag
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
            Name "Composite"
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment CompositeFrag
            ENDHLSL
        }
    }
}
