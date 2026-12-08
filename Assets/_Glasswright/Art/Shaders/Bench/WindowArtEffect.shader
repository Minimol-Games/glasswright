// D13 · efeitos da peça de vidro (HTML: ct, gwSombraC, gwSilueta, lt, Hc) e o bloom da mesa (ftq_bloom).
// Os efeitos ficam numa folha, um canvas por peça no seu lugar (PieceSpriteSheet). Copy desenha o recorte da peça
// tirado da arte das peças (WindowArtRenderer.RenderPieces) no lugar do sprite dentro do canvas, com a escala do
// drawImage; Blur desfoca dentro do canvas de cada peça (fora dele é transparente, como no canvas do HTML); os
// passes finais pintam a cor do efeito. Tudo em px do canvas (y para baixo); a leitura (LOAD) converte para a linha
// do texel, que na RenderTexture vem de baixo para cima (texel y = altura − 1 − y do canvas).
// Entre os passes a cor fica pré-multiplicada; a saída final não (como as outras texturas da arte).
Shader "Glasswright/Bench/WindowArtEffect"
{
    Properties
    {
        _Sigma ("Blur sigma (px)", Float) = 1
        _Direction ("Blur direction", Vector) = (1, 0, 0, 0)
        _Map ("Scale xy, offset zw (canvas -> source)", Vector) = (1, 1, 0, 0)
        _Rect ("Canvas rect (x0, y0, x1, y1)", Vector) = (0, 0, 1, 1)
        _Color ("Effect color", Vector) = (0, 0, 0, 1)
        _P0 ("Gradient start", Vector) = (0, 0, 0, 0)
        _P1 ("Gradient end", Vector) = (1, 1, 0, 0)
        _Shift ("Rim shift (px)", Float) = 1
        _Footprint ("Downsample footprint (px of the source)", Vector) = (1, 1, 0, 0)
        _Saturation ("Saturate (CSS saturate())", Float) = 1
    }

    HLSLINCLUDE
    #include "WindowArtCommon.hlsl"

    TEXTURE2D(_EffectSource);
    float4 _EffectSourceSize; // largura e altura da fonte (o _TexelSize não vem com SetGlobalTexture)

    CBUFFER_START(UnityPerMaterial)
    float _Sigma, _Shift, _Saturation;
    float4 _Direction, _Map, _Rect, _Color, _P0, _P1, _Footprint;
    CBUFFER_END

    // O pixel p do canvas da fonte; fora dela é transparente.
    float4 Load(int2 p)
    {
        int2 size = int2(_EffectSourceSize.xy);
        if (any(p < 0) || any(p >= size)) return 0;
        return LOAD_TEXTURE2D(_EffectSource, int2(p.x, size.y - 1 - p.y));
    }

    int2 Pixel(Varyings i) { return int2(floor(i.canvasPos)); }

    // Dentro do canvas da peça (_Rect); fora é transparente.
    float4 LoadInRect(int2 p)
    {
        if (p.x < (int)_Rect.x || p.y < (int)_Rect.y || p.x >= (int)_Rect.z || p.y >= (int)_Rect.w) return 0;
        return Load(p);
    }

    float4 Premultiply(float4 c) { return float4(c.rgb * c.a, c.a); }
    float4 Unpremultiply(float4 c) { return float4(c.a > 0 ? c.rgb / c.a : 0, c.a); }

    // Bilinear na cor pré-multiplicada, com p em px da fonte (centro do texel em +0,5).
    float4 Bilinear(float2 p)
    {
        float2 q = p - 0.5;
        int2 i = int2(floor(q));
        float2 f = q - i;
        float4 a = Premultiply(Load(i)), b = Premultiply(Load(i + int2(1, 0)));
        float4 c = Premultiply(Load(i + int2(0, 1))), d = Premultiply(Load(i + int2(1, 1)));
        return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
    }

    // 0: a arte da peça (só ela, pelo recorte desenhado) no lugar do sprite no canvas: fonte = (canvas − zw) / xy.
    float4 CopyFrag(Varyings i) : SV_Target
    {
        return Bilinear((i.canvasPos - _Map.zw) / _Map.xy);
    }

    // 1: gaussiana em uma direção (HTML: filter blur(Npx), N = desvio padrão), raio 3σ, só dentro do canvas.
    float4 BlurFrag(Varyings i) : SV_Target
    {
        int2 p = Pixel(i);
        int2 d = int2(_Direction.xy);
        int r = (int)ceil(_Sigma * 3);
        float4 sum = 0;
        float total = 0;
        for (int j = -r; j <= r; j++)
        {
            float w = exp(-(j * j) / (2 * _Sigma * _Sigma));
            sum += LoadInRect(p + d * j) * w;
            total += w;
        }
        return sum / total;
    }

    // 2: sombra (ct, gwSombraC): source-in com a cor do efeito, alfa = alfa da cor · alfa desfocado.
    float4 ShadowFrag(Varyings i) : SV_Target
    {
        float a = LoadInRect(Pixel(i)).a;
        return float4(_Color.rgb, _Color.a * a);
    }

    // 3: espessura (gwSilueta): source-atop com a cor do efeito sobre o sprite.
    float4 ThicknessFrag(Varyings i) : SV_Target
    {
        float4 c = Unpremultiply(LoadInRect(Pixel(i)));
        return float4(Over(c.rgb, _Color), c.a);
    }

    // 4: luz colorida (lt): depois do desfoque, saturate(1,6) da CSS na cor sem pré-multiplicar (sRGB).
    float4 GlowFrag(Varyings i) : SV_Target
    {
        float4 c = Unpremultiply(LoadInRect(Pixel(i)));
        const float s = 1.6;
        float3x3 m = float3x3(
            0.213 + 0.787 * s, 0.715 - 0.715 * s, 0.072 - 0.072 * s,
            0.213 - 0.213 * s, 0.715 + 0.285 * s, 0.072 - 0.072 * s,
            0.213 - 0.213 * s, 0.715 - 0.715 * s, 0.072 + 0.928 * s);
        return float4(saturate(mul(m, c.rgb)), c.a);
    }

    // 5: relevo (Hc): o sprite; por cima, em source-atop, o gradiente de luz de _P0 a _P1; e o fio de luz
    // rgba(255,250,236,.62) onde o sprite tem alfa e o sprite descido _Shift px não tem.
    float4 ReliefFrag(Varyings i) : SV_Target
    {
        int2 p = Pixel(i);
        float4 c = Unpremultiply(LoadInRect(p));
        float4 g = GradientAt(LinearT(i.canvasPos, _P0.xy, _P1.xy), float4(0, 0.3, 0.6, 1),
            float4(255, 246, 226, 0.22 * 255) / 255, float4(255, 246, 226, 0.04 * 255) / 255,
            float4(0, 0, 0, 0), float4(12, 6, 2, 0.16 * 255) / 255, 4);
        float3 rgb = Over(c.rgb, g);
        float rim = 0.62 * c.a * (1 - LoadInRect(p - int2(0, (int)_Shift)).a);
        float a = rim + c.a * (1 - rim);
        rgb = a > 0 ? (float3(255, 250, 236) / 255 * rim + rgb * c.a * (1 - rim)) / a : 0;
        return float4(rgb, a);
    }

    // 6: bloom, redução: média de 3 × 3 amostras bilineares na área da fonte que cai neste pixel.
    float4 DownsampleFrag(Varyings i) : SV_Target
    {
        float2 corner = floor(i.canvasPos) * _Footprint.xy;
        float4 sum = 0;
        for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
                sum += Bilinear(corner + (float2(x, y) + 0.5) / 3 * _Footprint.xy);
        return sum / 9;
    }

    // 7: tira a pré-multiplicação (saída do bloom).
    float4 UnpremultiplyFrag(Varyings i) : SV_Target
    {
        return Unpremultiply(Load(Pixel(i)));
    }

    // 8: tira a pré-multiplicação e satura como o saturate(_Saturation) da CSS, na cor sem pré-multiplicar (saída do
    // florescer da mesa completa).
    float4 SaturateFrag(Varyings i) : SV_Target
    {
        float4 c = Unpremultiply(Load(Pixel(i)));
        float s = _Saturation;
        float3x3 m = float3x3(
            0.213 + 0.787 * s, 0.715 - 0.715 * s, 0.072 - 0.072 * s,
            0.213 - 0.213 * s, 0.715 + 0.285 * s, 0.072 - 0.072 * s,
            0.213 - 0.213 * s, 0.715 - 0.715 * s, 0.072 + 0.928 * s);
        return float4(saturate(mul(m, c.rgb)), c.a);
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
            Name "Shadow"
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment ShadowFrag
            ENDHLSL
        }
        Pass
        {
            Name "Thickness"
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment ThicknessFrag
            ENDHLSL
        }
        Pass
        {
            Name "Glow"
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment GlowFrag
            ENDHLSL
        }
        Pass
        {
            Name "Relief"
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment ReliefFrag
            ENDHLSL
        }
        Pass
        {
            Name "Downsample"
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment DownsampleFrag
            ENDHLSL
        }
        Pass
        {
            Name "Unpremultiply"
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment UnpremultiplyFrag
            ENDHLSL
        }
        Pass
        {
            Name "Saturate"
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment SaturateFrag
            ENDHLSL
        }
    }
}
