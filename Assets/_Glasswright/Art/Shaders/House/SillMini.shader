// C01 · a miniatura de um vitral entregue no peitoril: papel claro, a arte centrada e a borda escura, com a claridade da
// hora (HTML: ge.sillRefresh, canvas de 140 × 180 px com #e9e2d2, borda #3c3833 de 4 px).
Shader "Glasswright/House/SillMini"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Window art", 2D) = "gray" {}
        _Fit ("Art size (fraction of the mini)", Vector) = (0.9, 0.9, 0, 0)
        _Paper ("Paper", Color) = (0.914, 0.886, 0.824, 1)
        _Border ("Border", Color) = (0.235, 0.22, 0.2, 1)
        _BorderWidth ("Border (fraction of width, height)", Vector) = (0.0286, 0.0222, 0, 0)
        _Brightness ("Light", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
            float4 _Fit;
            float4 _Paper;
            float4 _Border;
            float4 _BorderWidth;
            float _Brightness;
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
                float2 uv = (i.uv - 0.5) / _Fit.xy + 0.5;
                float4 art = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float inside = all(uv > 0) && all(uv < 1) ? art.a : 0;
                float3 c = lerp(_Paper.rgb, art.rgb, inside);
                float2 edge = min(i.uv, 1 - i.uv);
                if (any(edge < _BorderWidth.xy)) c = _Border.rgb;
                return float4(c * _Brightness, 1);
            }
            ENDHLSL
        }
    }
}
