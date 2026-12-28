// C05, C10 · luz somada à cena, sem profundidade própria: o halo em volta da janela (HTML: H.haloMat, o degradê radial)
// e o feixe do sol (HTML: Fo, cor única).
Shader "Glasswright/House/LightGlow"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _Opacity ("Opacity", Float) = 0
        [Toggle(_FADE)] _Fade ("Beam: fades from v = 1 to v = 0", Float) = 0
        [Toggle(_HALO)] _Halo ("Halo: radial gradient with a clear centre", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Cull Off ZWrite Off Blend One One

        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _ _HALO _FADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float _Opacity;
            float _Fade;
            float _Halo;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.uv = input.uv;
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float a = 1;
                #if defined(_HALO)
                // HTML: 0,42 → 0; 0,52 → 0,42; 0,7 → 0,14; 1 → 0.
                float r = length(i.uv - 0.5) * 2;
                a = r < 0.52 ? 0.42 * saturate((r - 0.42) / 0.1)
                    : r < 0.7 ? lerp(0.42, 0.14, (r - 0.52) / 0.18)
                    : 0.14 * saturate((1 - r) / 0.3);
                #elif defined(_FADE)
                // HTML: Fo, a cor do vértice na janela e preto na ponta.
                a = i.uv.y;
                #endif
                return float4(_BaseColor.rgb * a * _Opacity, 0);
            }
            ENDHLSL
        }
    }
}
