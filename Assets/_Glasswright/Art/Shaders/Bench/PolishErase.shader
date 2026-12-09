// D07 · o pano tira o pó das camadas (TablePolishLayer): cada estampa é um quad na textura das camadas, e o gradiente
// radial do HTML (de ,25 do raio a 1, com o alfa AL da camada no miolo e 0 na borda) multiplica cada camada por
// 1 − AL·g, como o destination-out do canvas (HTML: estampa, createRadialGradient(px, py, RAD·,25, px, py, RAD)).
//
// Vértice: posição em px do tabuleiro (a matriz leva à textura); uv0 = o ponto em px do tabuleiro; uv1 = o centro da
// estampa e o raio.
Shader "Glasswright/Bench/PolishErase"
{
    Properties
    {
        _LayerErase ("Quanto tira de cada camada no miolo (HTML: AL)", Vector) = (.5, .2, .14, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Zero OneMinusSrcColor, Zero One

        Pass
        {
            Name "Erase"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _LayerErase;

            struct Attributes
            {
                float3 position : POSITION;
                float2 uv0 : TEXCOORD0;
                float3 uv1 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 board : TEXCOORD0;
                nointerpolation float3 stamp : TEXCOORD1;
            };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.position = mul(UNITY_MATRIX_VP, float4(i.position, 1));
                o.board = i.uv0;
                o.stamp = i.uv1;
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.board - i.stamp.xy);
                float r0 = i.stamp.z * .25;
                float g = saturate(1 - (r - r0) / (i.stamp.z - r0));
                return float4(_LayerErase.xyz * g, 0);
            }
            ENDHLSL
        }
    }
}
