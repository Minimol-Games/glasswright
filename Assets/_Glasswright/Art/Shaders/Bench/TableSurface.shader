// D13 · o fundo da mesa (HTML: _desenharFundo), num quad que cobre a tela lógica. A conta é a do canvas, nos bytes
// sRGB: a madeira do tampo (ir) em padrão que acompanha a câmera, a luz do tampo (gwTampoLuz) e o tabuleiro
// (_desenharTabuleiro, extraído em Board_*). As texturas guardam os bytes do HTML (importadas sem sRGB); no fim a
// cor volta a ser linear para o projeto (Linear Color Space), e o framebuffer sRGB grava de novo os mesmos bytes.
Shader "Glasswright/Bench/TableSurface"
{
    Properties
    {
        [NoScaleOffset] _Wood ("Madeira do tampo (ir)", 2D) = "black" {}
        [NoScaleOffset] _BoardLit ("Tabuleiro aceso, luz cheia", 2D) = "clear" {}
        [NoScaleOffset] _BoardLitDim ("Tabuleiro aceso, luz no começo", 2D) = "clear" {}
        [NoScaleOffset] _BoardUnlit ("Tabuleiro apagado", 2D) = "clear" {}
        _Cam ("Câmera: zoom, tx, ty, pxr", Vector) = (1, 0, 0, 1)
        _Light ("Luz: acesa (0/1), luzMesa", Vector) = (1, 1, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Transparent-100" }
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_Wood); SAMPLER(sampler_Wood);
            TEXTURE2D(_BoardLit); SAMPLER(sampler_BoardLit);
            TEXTURE2D(_BoardLitDim);
            TEXTURE2D(_BoardUnlit);

            CBUFFER_START(UnityPerMaterial)
            float4 _Cam;
            float4 _Light;
            CBUFFER_END

            // HTML: J (tabuleiro) e a margem de 150 px do canvas do tabuleiro.
            static const float2 BoardMin = float2(560 - 150, 140 - 150);
            static const float BoardSize = 800 + 300;
            static const float2 Screen = float2(1920, 1080);

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.uv = input.uv;
                return o;
            }

            // Canvas: "source-over" com alfa reto.
            float3 Over(float3 dst, float3 src, float a) { return dst * (1 - a) + src * a; }

            // Imagem do HTML (y para baixo) → uv da textura da Unity (y para cima).
            float2 ImageUv(float2 p) { return float2(p.x, 1 - p.y); }

            float4 Frag(Varyings i) : SV_Target
            {
                float z = _Cam.x, pxr = _Cam.w;
                float2 t = _Cam.yz;
                float2 canvas = float2(i.uv.x, 1 - i.uv.y) * Screen; // px lógicos, y para baixo
                float2 d = canvas * pxr;                              // px do canvas do fundo
                float2 size = round(Screen * pxr);

                // Madeira: a imagem ir() reduzida a k = pxr · zoom · 0,95 e repetida a partir de (tx − 37, ty − 120).
                float k = pxr * z * .95;
                float2 woodPx = max(8, round(float2(1024, 768) * k));
                float2 woodUv = (d - round(pxr * (t - float2(37, 120)))) / woodPx;
// Sem mipmap: o HTML reduz a imagem uma vez (drawImage bilinear) e repete o resultado pixel a pixel.
                float3 c = SAMPLE_TEXTURE2D_LOD(_Wood, sampler_Wood, ImageUv(frac(woodUv)), 0).rgb;

                // gwTampoLuz: um radial quente do alto à esquerda e um escurecer embaixo.
                float r = length(d - float2(size.x * .26, -size.y * .05)) / (size.x * .95);
                float4 g = r < .55
                    ? lerp(float4(255, 232, 180, .17 * 255), float4(255, 226, 170, .05 * 255), r / .55)
                    : lerp(float4(255, 226, 170, .05 * 255), float4(255, 226, 170, 0), saturate((r - .55) / .45));
                c = Over(c, g.rgb / 255, g.a / 255);
                float l = saturate((d.y - size.y * .55) / (size.y * .45));
                c = Over(c, float3(18, 8, 2) / 255, .16 * l);

                // Tabuleiro, no mundo da mesa (debaixo da câmera).
                float2 world = (canvas - t) / z;
                float2 b = (world - BoardMin) / BoardSize;
                if (all(b >= 0) && all(b <= 1))
                {
                    float2 uv = ImageUv(b);
                    float4 p;
                    if (_Light.x > .5)
                    {
                        // Entre a luz no começo e a luz cheia, em alfa pré-multiplicado.
                        float4 lit = SAMPLE_TEXTURE2D(_BoardLit, sampler_BoardLit, uv);
                        float4 dim = SAMPLE_TEXTURE2D(_BoardLitDim, sampler_BoardLit, uv);
                        p = lerp(float4(dim.rgb * dim.a, dim.a), float4(lit.rgb * lit.a, lit.a), _Light.y);
                    }
                    else
                    {
                        float4 u = SAMPLE_TEXTURE2D(_BoardUnlit, sampler_BoardLit, uv);
                        p = float4(u.rgb * u.a, u.a);
                    }
                    c = c * (1 - p.a) + p.rgb;
                }

                #if !defined(UNITY_COLORSPACE_GAMMA)
                c = SRGBToLinear(c);
                #endif
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
}
