// M04 (estudo de look) · feixes e poeira dos vitrais ("GW • Luz filtrada" e "GW • Fibras iluminadas" do Blender).
// Blender: Transparent + Emission (aditivo). Emissão = cor de vértice × cor da luz × intensidade
//          [× MapRange(distância(posição no mundo, vitrola), a, b -> c, d) na Luz filtrada].
// As cores de vértice chegam em sRGB (FBX padrão do Blender) e são linearizadas aqui.
Shader "Glasswright/LookDev/GW_LuzAditiva"
{
    Properties
    {
        [HDR] _LightColor ("Cor da luz (linear)", Color) = (1, 1, 1, 1)
        _Intensity ("Intensidade", Float) = 1
        [Toggle] _Falloff ("Respiro pela distância à vitrola", Float) = 0
        _VitrolaPos ("Vitrola (mundo da Unity)", Vector) = (0, 0, 0, 0)
        _FalloffRange ("Distância de, até -> fator de, até", Vector) = (0.46, 1.52, 0.11, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Aditivo"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _LightColor; float _Intensity; float _Falloff; float4 _VitrolaPos; float4 _FalloffRange;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 color : TEXCOORD1; };
            V vert(A i)
            {
                V o; o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = SRGBToLinear(i.color.rgb);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float k = _Intensity;
                if (_Falloff > 0.5)
                {
                    float d = distance(i.positionWS, _VitrolaPos.xyz);
                    float t = saturate((d - _FalloffRange.x) / max(1e-5, _FalloffRange.y - _FalloffRange.x)); // MapRange com clamp
                    k *= lerp(_FalloffRange.z, _FalloffRange.w, t);
                    // Preserva o espectro das faixas, reduzindo a soma das caudas tênues.
                    float peak = max(i.color.r,max(i.color.g,i.color.b));
                    k *= lerp(0.26,0.98,smoothstep(0.002,0.035,peak));
                }
                return half4(i.color * _LightColor.rgb * k, 0);
            }
            ENDHLSL
        }
    }
}
