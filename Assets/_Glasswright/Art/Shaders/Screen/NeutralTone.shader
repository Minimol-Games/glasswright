// C04 · o tom Neutral do three.js (Khronos PBR Neutral, exposição 1) e a vinheta quente da casa 3D (NeutralToneFeature).
// HTML: NeutralToneMapping e #gwViw: radial-gradient(ellipse 78% 84%, rgba(43,28,17,0) 58%, rgba(43,28,17,.35) 100%).
Shader "Glasswright/Screen/NeutralTone"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Name "NeutralTone"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _GwVignette;

            float3 Neutral(float3 color)
            {
                const float start = 0.8 - 0.04;
                const float desaturation = 0.15;
                float low = min(color.r, min(color.g, color.b));
                color -= low < 0.08 ? low - 6.25 * low * low : 0.04;
                float peak = max(color.r, max(color.g, color.b));
                if (peak < start) return color;
                float d = 1 - start;
                float newPeak = 1 - d * d / (peak + d - start);
                color *= newPeak / peak;
                float g = 1 - 1 / (desaturation * (peak - newPeak) + 1);
                return lerp(color, newPeak.xxx, g);
            }

            float4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, i.texcoord);
                float3 color = saturate(Neutral(max(c.rgb, 0)));
                float t = length((i.texcoord - 0.5) / float2(0.78, 0.84));
                float amount = 0.35 * saturate((t - 0.58) / 0.42) * _GwVignette;
                // O CSS mistura em sRGB.
                float3 screen = lerp(LinearToSRGB(color), float3(43, 28, 17) / 255, amount);
                return float4(SRGBToLinear(screen), c.a);
            }
            ENDHLSL
        }
    }
}
