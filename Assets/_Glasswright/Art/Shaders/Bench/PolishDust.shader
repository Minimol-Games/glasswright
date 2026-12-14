// D07 · o pó de giz do polimento por cima da mesa (TablePolishLayer): as três camadas do gwPoPrepara, com a mesma cor,
// compostas em source-over (alfa = 1 − (1 − a)(1 − b)(1 − c)), recortadas pela silhueta (a malha é a silhueta) e
// esmaecidas no fim (HTML: o canvas .ftq-giz com os layers desenhados por comp, e o opacity do fim).
//
// _ColorTex: a cor do raster em bytes sRGB (textura linear), com a cor multiplicada pelo "dentro" e o dentro no alfa,
// para o bilinear não puxar o preto de fora (como o drawImage pré-multiplicado do canvas).
// _LayersTex: o alfa de cada camada em r, g, b, já com as estampas do pano apagadas (TablePolishLayer).
// Vértice: uv0 = posição no tabuleiro, de 0 a 1, com y para baixo.
Shader "Glasswright/Bench/PolishDust"
{
    Properties
    {
        [NoScaleOffset] _ColorTex ("Cor do pó (bytes sRGB, dentro no alfa)", 2D) = "black" {}
        [NoScaleOffset] _LayersTex ("Alfa das três camadas (r, g, b)", 2D) = "black" {}
        _Opacity ("Opacidade", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_ColorTex); SAMPLER(sampler_ColorTex);
            TEXTURE2D(_LayersTex); SAMPLER(sampler_LayersTex);
            float _Opacity;

            struct Attributes
            {
                float3 position : POSITION;
                float2 uv0 : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.position = TransformObjectToHClip(i.position);
                o.uv = i.uv0;
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                // As texturas têm a linha 0 embaixo; o tabuleiro, em cima.
                float2 uv = float2(i.uv.x, 1 - i.uv.y);
                float4 c = SAMPLE_TEXTURE2D(_ColorTex, sampler_ColorTex, uv);
                float3 rgb = c.a > 1e-4 ? c.rgb / c.a : 0;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                rgb = SRGBToLinear(rgb);
                #endif
                float3 l = saturate(SAMPLE_TEXTURE2D(_LayersTex, sampler_LayersTex, uv).rgb);
                float a = (1 - (1 - l.r) * (1 - l.g) * (1 - l.b)) * _Opacity;
                return float4(rgb * a, a);
            }
            ENDHLSL
        }
    }
}
