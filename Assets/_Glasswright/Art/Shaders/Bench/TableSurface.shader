// D13 · o fundo da mesa (HTML: _desenharFundo) e o que fica deitado nele, num quad que cobre a tela lógica. A conta é
// a do canvas, nos bytes sRGB: a madeira do tampo (ir) em padrão que acompanha a câmera, a luz do tampo
// (gwTampoLuz), o tabuleiro (_desenharTabuleiro, extraído em Board_*) com a silhueta do vitral (halo, preenchimento e
// traço tracejado) e as camadas das peças encaixadas (desenhar: fio de luz, vidro, ftq_bloom e gwBrilhoMesa). As
// texturas guardam os bytes do HTML (importadas sem sRGB, ou desenhadas pelo WindowArtRenderer); no fim a cor volta
// a ser linear para o projeto (Linear Color Space), e o framebuffer sRGB grava de novo os mesmos bytes.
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
        [NoScaleOffset] _SilMask ("Silhueta: R preenchimento, G traço (canvas do tabuleiro)", 2D) = "black" {}
        [NoScaleOffset] _SilHalo ("Halo: R silhueta, G desfocada (J ± 40, escala 0,35)", 2D) = "black" {}
        [NoScaleOffset] _PlacedGlass ("Camada do vidro (J ± 40)", 2D) = "clear" {}
        [NoScaleOffset] _PlacedGlow ("Fio de luz, pré-multiplicado (J ± 40)", 2D) = "clear" {}
        [NoScaleOffset] _Bloom ("Bloom da camada do vidro (J ± 40)", 2D) = "clear" {}
        [NoScaleOffset] _Loose ("Peças soltas, na tela (pré-multiplicada)", 2D) = "clear" {}
        _Silhouette ("Silhueta: visível (0/1); peças soltas: há (0/1)", Vector) = (0, 0, 0, 0)
        _Layers ("Camadas: há (0/1), alfa do fio, alfa do bloom, alfa do brilho", Vector) = (0, 0, 0, 0)
        _Sheen ("Brilho: faixas k = −2…1, px da mesa (acima de 1e8 = sem faixa)", Vector) = (1000000000, 1000000000, 1000000000, 1000000000)
        _Sheen2 ("Brilho: faixa k = 2, meia largura (px da mesa)", Vector) = (1000000000, 70, 0, 0)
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
            TEXTURE2D(_SilMask); SAMPLER(sampler_SilMask);
            TEXTURE2D(_SilHalo); SAMPLER(sampler_SilHalo);
            TEXTURE2D(_PlacedGlass); SAMPLER(sampler_PlacedGlass);
            TEXTURE2D(_PlacedGlow);
            TEXTURE2D(_Bloom); SAMPLER(sampler_Bloom);
            TEXTURE2D(_Loose); SAMPLER(sampler_Loose);

            CBUFFER_START(UnityPerMaterial)
            float4 _Cam;
            float4 _Light;
            float4 _Silhouette;
            float4 _Layers;
            float4 _Sheen;
            float4 _Sheen2;
            CBUFFER_END

            // HTML: J (tabuleiro) e a margem de 150 px do canvas do tabuleiro.
            static const float2 BoardMin = float2(560 - 150, 140 - 150);
            static const float BoardSize = 800 + 300;
            static const float4 J = float4(560, 140, 800, 800);
            // Camadas das peças e halo: J com 40 px de cada lado.
            static const float2 LayerMin = float2(560 - 40, 140 - 40);
            static const float LayerSize = 800 + 80;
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

            // Cobertura de um retângulo arredondado (x, y, largura, altura) de raio radius no ponto p, com borda de
            // aa px da mesa, como o clip antisserrilhado do canvas.
            float RoundRect(float2 p, float4 r, float radius, float aa)
            {
                float2 c = r.xy + r.zw / 2;
                float2 q = abs(p - c) - (r.zw / 2 - radius);
                float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - radius;
                return saturate(.5 - d / aa);
            }

            // Faixa do brilho da mesa (gwBrilhoMesa): gradiente 0 → ,075 → 0 entre off − hw e off + hw na diagonal.
            float Band(float u, float off, float hw)
            {
                if (off > 1e8) return 0;
                float t = (u - (off - hw)) / (2 * hw);
                return t <= 0 || t >= 1 ? 0 : .075 * (1 - abs(2 * t - 1));
            }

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

                    // A silhueta do vitral no tabuleiro (HTML: _desenharTabuleiro, depois dos cantos).
                    if (_Silhouette.x > .5)
                    {
                        float o = _Light.y;
                        bool lit = _Light.x > .5;
                        float2 sil = SAMPLE_TEXTURE2D(_SilMask, sampler_SilMask, uv).rg;
                        if (lit)
                        {
                            // Halo recortado pelo vão (J + 24, raio 14), alfa ,35 + ,65 · luz.
                            float2 hb = (world - LayerMin) / LayerSize;
                            float2 h = SAMPLE_TEXTURE2D(_SilHalo, sampler_SilHalo, ImageUv(hb)).rg;
                            float clip = RoundRect(world, float4(J.xy + 24, J.zw - 48), 14, .5);
                            float ga = (.35 + .65 * o) * clip;
                            // A sombra (255, 230, 170, ,9) do alfa da forma (,9) desfocado; a forma por cima.
                            c = Over(c, float3(255, 230, 170) / 255, ga * .81 * h.g);
                            c = Over(c, float3(255, 252, 240) / 255, ga * .9 * h.r);
                        }
                        float4 fill = lit
                            ? float4(255, round(246 + 8 * o), round(228 + 22 * o), round((.5 + .2 * o) * 100) / 100 * 255)
                            : float4(150, 140, 126, .7 * 255);
                        c = Over(c, fill.rgb / 255, fill.a / 255 * sil.r);
                        float4 dash = lit ? float4(96, 74, 52, .5 * 255) : float4(40, 34, 28, .6 * 255);
                        c = Over(c, dash.rgb / 255, dash.a / 255 * sil.g);
                    }
                }

                // As peças encaixadas (HTML: desenhar, depois do fundo, no mundo da câmera).
                float2 lb = (world - LayerMin) / LayerSize;
                if (_Layers.x > .5 && all(lb >= 0) && all(lb <= 1))
                {
                    float2 luv = ImageUv(lb);
                    float4 glow = SAMPLE_TEXTURE2D(_PlacedGlow, sampler_PlacedGlass, luv);
                    c = c * (1 - glow.a * _Layers.y) + glow.rgb * _Layers.y;
                    float4 g = SAMPLE_TEXTURE2D(_PlacedGlass, sampler_PlacedGlass, luv);
                    c = Over(c, g.rgb, g.a);
                    if (_Layers.z > 0)
                    {
                        // ftq_bloom: screen com alfa global.
                        float4 bl = SAMPLE_TEXTURE2D(_Bloom, sampler_Bloom, luv);
                        float a = bl.a * _Layers.z;
                        c = c * (1 - a) + (c + bl.rgb - c * bl.rgb) * a;
                    }
                    if (_Layers.w > 0)
                    {
                        // gwBrilhoMesa: faixas em lighter na caixa J ± 10, recortadas pela silhueta.
                        float2 bb = (world - BoardMin) / BoardSize;
                        float inside = all(world >= J.xy - 10) && all(world <= J.xy + J.zw + 10) ? 1 : 0;
                        float silFill = SAMPLE_TEXTURE2D(_SilMask, sampler_SilMask, ImageUv(bb)).r;
                        float u = dot(world - (J.xy + J.zw / 2), float2(.70711, .70711));
                        float a = Band(u, _Sheen.x, _Sheen2.y) + Band(u, _Sheen.y, _Sheen2.y)
                            + Band(u, _Sheen.z, _Sheen2.y) + Band(u, _Sheen.w, _Sheen2.y)
                            + Band(u, _Sheen2.x, _Sheen2.y);
                        c = min(1, c + float3(255, 246, 222) / 255 * a * inside * silFill * _Layers.w);
                    }
                }

                // As peças soltas (HTML: desenhar, depois das camadas e dos tapetes): a camada na tela, pré-multiplicada.
                if (_Silhouette.y > .5)
                {
                    float4 lo = SAMPLE_TEXTURE2D_LOD(_Loose, sampler_Loose, ImageUv(d / size), 0);
                    c = c * (1 - lo.a) + lo.rgb;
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
