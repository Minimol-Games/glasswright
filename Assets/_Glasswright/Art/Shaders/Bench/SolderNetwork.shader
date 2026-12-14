// D06 · a rede acesa no fim da solda (TableSolderLayer): o canvas da rede (WindowArtRenderer.RenderSolderNetwork, cor
// pré-multiplicada em bytes sRGB) no seu retângulo da mesa, recortado pelo círculo da luz e somado em screen
// (HTML: globalCompositeOperation = "screen", arc, clip, drawImage do _canvasJuntas). Com o fundo opaco, screen com
// alfa dá fundo + αs·Cs·(1 − fundo): Blend OneMinusDstColor One sobre a cor pré-multiplicada.
//
// Vértice: uv0 = posição em px da mesa (y para baixo); uv1 = centro do círculo, raio, globalAlpha.
Shader "Glasswright/Bench/SolderNetwork"
{
    Properties
    {
        [NoScaleOffset] _NetworkTex ("Canvas da rede (pré-multiplicado)", 2D) = "clear" {}
        _NetworkRect ("Retângulo do canvas na mesa (x, y, w, h)", Vector) = (0, 0, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend OneMinusDstColor One, Zero One

        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_NetworkTex); SAMPLER(sampler_NetworkTex);
            float4 _NetworkRect;

            struct Attributes
            {
                float3 position : POSITION;
                float2 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 table : TEXCOORD0;
                nointerpolation float4 light : TEXCOORD1;
            };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.position = TransformObjectToHClip(i.position);
                o.table = i.uv0;
                o.light = i.uv1;
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.table;
                float aa = max(fwidth(p.x), fwidth(p.y));
                float clip = saturate(.5 - (length(p - i.light.xy) - i.light.z) / max(aa, 1e-4));
                // A textura tem y para baixo, como o canvas.
                float2 uv = (p - _NetworkRect.xy) / _NetworkRect.zw;
                if (any(uv < 0) || any(uv > 1)) return 0;
                float4 c = SAMPLE_TEXTURE2D(_NetworkTex, sampler_NetworkTex, float2(uv.x, 1 - uv.y));
                float a = c.a;
                float3 rgb = a > 0 ? c.rgb / a : 0;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                rgb = SRGBToLinear(rgb);
                #endif
                return float4(rgb * a * i.light.w * clip, 0);
            }
            ENDHLSL
        }
    }
}
