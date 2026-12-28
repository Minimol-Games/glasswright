// C05 · um grão de poeira na luz: um disco que some na borda, somado à cena, do mesmo tamanho em qualquer lente (HTML:
// PointsMaterial com sizeAttenuation, que divide pela distância e não olha o campo de visão).
Shader "Glasswright/House/SunDust"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 0.941, 0.816, 1)
        _Opacity ("Opacity", Float) = 0.5
        _Size ("Size", Float) = 0.035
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float _Opacity;
            float _Size;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float2 corner : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 corner : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.positionCS.xy += input.corner * _Size * 0.5 * float2(_ScreenParams.y / _ScreenParams.x, 1);
                o.corner = input.corner;
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                return float4(_BaseColor.rgb * saturate(1 - length(i.corner)) * _Opacity, 0);
            }
            ENDHLSL
        }
    }
}
