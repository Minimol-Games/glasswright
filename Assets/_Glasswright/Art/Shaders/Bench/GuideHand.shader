// D10 · a mão-guia do montar por cima da mesa (HTML: M7.desenhar, depois do v.desenhar, no mundo da câmera): o anel 1
// do radial, o fantasma da peça indo ao lugar e a mão. A malha vem pronta do TableGuideHandLayer, no mundo da mesa,
// e cada vértice diz o que desenhar (uv1.x) e o globalAlpha (uv1.y):
//   0 · o anel 1: o G da máscara do anel (uv0, 0–1) com a cor _RingColor (HTML: fill(pathAneis[1]));
//   1 · o fantasma de uma peça de vidro: a arte acesa das peças (_Front) no px uv0 (y para baixo), bilinear;
//   2 · o fantasma de uma tira de chumbo: a folha das tiras (_Lead), como o 1;
//   3 · a mão: a textura tirada do canvas (_HandTex: R o preenchimento, G o contorno, B a sombra do preenchimento),
//       composta como o canvas a desenha: a sombra (shadowColor · alfa do preenchimento), o preenchimento e o traço.
// As cores ficam em bytes sRGB como no canvas e viram lineares no fim (Linear Color Space); alfa pré-multiplicado.
Shader "Glasswright/Bench/GuideHand"
{
    Properties
    {
        [NoScaleOffset] _HandTex ("Mão (R preenchimento, G contorno, B sombra)", 2D) = "black" {}
        _HandFill ("Preenchimento da mão (bytes sRGB 0–1, alfa)", Vector) = (1, 0.972549, 0.92549, 0.9)
        _HandStroke ("Contorno da mão (bytes sRGB 0–1, alfa)", Vector) = (0.156863, 0.117647, 0.094118, 0.55)
        _HandShadow ("Sombra da mão (bytes sRGB 0–1, alfa)", Vector) = (0, 0, 0, 0.35)
        _RingColor ("Anel 1 (bytes sRGB 0–1)", Vector) = (1, 0.839216, 0.470588, 1)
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

            TEXTURE2D(_HandTex); SAMPLER(sampler_HandTex);
            TEXTURE2D(_RingMask); SAMPLER(sampler_RingMask);
            TEXTURE2D(_Front);
            TEXTURE2D(_Lead);
            float4 _FrontSize, _LeadSize;
            float4 _HandFill, _HandStroke, _HandShadow, _RingColor;

            struct Attributes { float3 position : POSITION; float4 uv : TEXCOORD0; float4 draw : TEXCOORD1; };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 uv : TEXCOORD0;
                nointerpolation float4 draw : TEXCOORD1;
            };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.position = TransformObjectToHClip(i.position);
                o.uv = i.uv;
                o.draw = i.draw;
                return o;
            }

            // O pixel p (y para baixo) da fonte, pré-multiplicado; fora dela é transparente (como o TableSprites).
            float4 LoadP(Texture2D t, float2 size, int2 p)
            {
                int2 s = int2(size);
                if (any(p < 0) || any(p >= s)) return 0;
                float4 c = LOAD_TEXTURE2D(t, int2(p.x, s.y - 1 - p.y));
                return float4(c.rgb * c.a, c.a);
            }

            // Bilinear na cor pré-multiplicada, com p em px da fonte (centro do texel em +0,5), como o drawImage.
            float4 BilinearP(Texture2D t, float2 size, float2 p)
            {
                float2 q = p - 0.5;
                int2 i = int2(floor(q));
                float2 f = q - i;
                float4 a = LoadP(t, size, i), b = LoadP(t, size, i + int2(1, 0));
                float4 c = LoadP(t, size, i + int2(0, 1)), d = LoadP(t, size, i + int2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float4 Over(float4 dst, float3 rgb, float a) { return float4(rgb * a, a) + dst * (1 - a); }

            float4 Frag(Varyings i) : SV_Target
            {
                int mode = (int)round(i.draw.x);
                float alpha = i.draw.y;
                float4 c;
                if (mode == 0)
                {
                    float m = SAMPLE_TEXTURE2D(_RingMask, sampler_RingMask, i.uv.xy).g;
                    c = float4(_RingColor.rgb, 1) * m * alpha;
                }
                else if (mode == 1) c = BilinearP(_Front, _FrontSize.xy, i.uv.xy) * alpha;
                else if (mode == 2) c = BilinearP(_Lead, _LeadSize.xy, i.uv.xy) * alpha;
                else
                {
                    float3 h = SAMPLE_TEXTURE2D(_HandTex, sampler_HandTex, i.uv.xy).rgb;
                    // HTML: a sombra leva o alfa do preenchimento (,9); o traço vem sem sombra.
                    c = float4(_HandShadow.rgb, 1) * (_HandShadow.a * _HandFill.a * h.b);
                    c = Over(c, _HandFill.rgb, _HandFill.a * h.r);
                    c = Over(c, _HandStroke.rgb, _HandStroke.a * h.g);
                    c *= alpha;
                }
                if (c.a > 0) c.rgb = SRGBToLinear(saturate(c.rgb / c.a)) * c.a;
                return c;
            }
            ENDHLSL
        }
    }
}
