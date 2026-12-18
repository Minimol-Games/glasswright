// M06.5 · cartão de personagem recortado (Sr. Pell): cor da ilustração sem luz (emissão 1 do Blender),
// recorte alfa e as mesmas bordas recortadas nos passes de sombra, profundidade e normais.
// O URP Unlit não tem ShadowCaster; por isso o Pell estático da M04.1 não projetava sombra.
Shader "Glasswright/LookDev/GW_CartaoRecortado"
{
    Properties
    {
        [MainTexture] _BaseMap ("Ilustração", 2D) = "white" {}
        [MainColor] _BaseColor ("Cor", Color) = (1, 1, 1, 1)
        _Cutoff ("Limiar de alfa", Range(0, 1)) = 0.55
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Faces", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Cutoff;
            half _Cull;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

        struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
        struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; };

        half4 Sample(float2 uv)
        {
            half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
            clip(c.a - _Cutoff);
            return c;
        }
        V VertBase(A i)
        {
            V o;
            o.pos = TransformObjectToHClip(i.pos.xyz);
            o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
            o.n = TransformObjectToWorldNormal(i.n);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex VertBase
            #pragma fragment Frag
            half4 Frag(V i) : SV_Target { return half4(Sample(i.uv).rgb, 1); }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex VertShadow
            #pragma fragment FragShadow
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            V VertShadow(A i)
            {
                V o;
                float3 p = TransformObjectToWorld(i.pos.xyz);
                float3 n = TransformObjectToWorldNormal(i.n);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 l = normalize(_LightPosition - p);
                #else
                    float3 l = _LightDirection;
                #endif
                float4 c = TransformWorldToHClip(ApplyShadowBias(p, n, l));
                #if UNITY_REVERSED_Z
                    c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.pos = c;
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.n = n;
                return o;
            }
            half4 FragShadow(V i) : SV_Target { Sample(i.uv); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex VertBase
            #pragma fragment FragDepth
            half FragDepth(V i) : SV_Target { Sample(i.uv); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex VertBase
            #pragma fragment FragNormals
            half4 FragNormals(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                Sample(i.uv);
                float3 n = normalize(front ? i.n : -i.n);
                return half4(n, 0);
            }
            ENDHLSL
        }
    }
}
