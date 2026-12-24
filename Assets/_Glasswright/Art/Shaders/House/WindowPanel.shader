// C10 · um painel do vitral na instalação: a faixa dele na arte do vitral, com o chumbo da emenda, sem luz própria
// além do tanto de claridade que passa (HTML: Go/regoPanel, MeshBasicMaterial com alphaTest 0,5, e j2). A arte guarda
// os bytes sRGB numa textura linear, como no WindowArtDisplay.
Shader "Glasswright/House/WindowPanel"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Window art", 2D) = "gray" {}
        _Rows ("Art rows (from, to)", Vector) = (0, 1, 0, 0)
        _Seams ("Lead on the seams (bottom, top), fraction of the panel", Vector) = (0, 0, 0, 0)
        _SeamColor ("Lead", Color) = (0.039, 0.039, 0.039, 1)
        _Brightness ("Light through the glass", Float) = 0.2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull Off

        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
            float4 _Rows;
            float4 _Seams;
            float4 _SeamColor;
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
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(i.uv.x, lerp(_Rows.x, _Rows.y, i.uv.y)));
                clip(c.a - 0.5);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                c.rgb = SRGBToLinear(c.rgb);
                #endif
                if (i.uv.y < _Seams.x || i.uv.y > 1 - _Seams.y) c.rgb = _SeamColor.rgb;
                return float4(c.rgb * _Brightness, 1);
            }
            ENDHLSL
        }
    }
}
