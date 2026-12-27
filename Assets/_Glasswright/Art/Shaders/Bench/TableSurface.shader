// D13 · o fundo da mesa (HTML: _desenharFundo) e o que fica deitado nele, num quad que cobre a tela lógica. A conta é
// a do canvas, nos bytes sRGB: a madeira do tampo (ir) em padrão que acompanha a câmera, a luz do tampo
// (gwTampoLuz), os feltros sob as tiras de chumbo (_desenharFeltro), o tabuleiro (_desenharTabuleiro, extraído em
// Board_*) com a silhueta do vitral (halo, preenchimento e traço tracejado) e as camadas das peças encaixadas
// (desenhar: fio de luz, vidro, ftq_bloom, gwBrilhoMesa e o chumbo com gwChumboRel), o fundo da caixa de vidros do
// corte de estrutura (_desenharCaixaVidros "fundo"), o brilho que corre a rede de chumbo (_brilhoRede) e, por cima, a
// camada das peças soltas. As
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
        _Light ("Luz: acesa (0/1), luzMesa, alto contraste (0/1)", Vector) = (1, 1, 0, 0)
        [NoScaleOffset] _SilMask ("Silhueta: R preenchimento, G traço (canvas do tabuleiro)", 2D) = "black" {}
        [NoScaleOffset] _SilHalo ("Halo: R silhueta, G desfocada (J ± 40, escala 0,35)", 2D) = "black" {}
        [NoScaleOffset] _PlacedGlass ("Camada do vidro (J ± 40)", 2D) = "clear" {}
        [NoScaleOffset] _PlacedGlow ("Fio de luz, pré-multiplicado (J ± 40)", 2D) = "clear" {}
        [NoScaleOffset] _Bloom ("Bloom da camada do vidro (J ± 40)", 2D) = "clear" {}
        [NoScaleOffset] _Loose ("Peças soltas, na tela (pré-multiplicada)", 2D) = "clear" {}
        [NoScaleOffset] _LooseHeld ("Peças na mão, na tela (pré-multiplicada)", 2D) = "clear" {}
        [NoScaleOffset] _LooseMultiply ("Luz colorida da mão: fator do multiply", 2D) = "white" {}
        [NoScaleOffset] _LooseScreen ("Luz colorida da mão: screen", 2D) = "black" {}
        [NoScaleOffset] _Mats ("Tapetes dos montes, no canvas (sRGB, pré-multiplicada)", 2D) = "clear" {}
        [NoScaleOffset] _PlacedLead ("Chumbo encaixado com o relevo, pré-multiplicado (J ± 40)", 2D) = "clear" {}
        _Lead ("Chumbo encaixado: há (0/1)", Vector) = (0, 0, 0, 0)
        _Felts ("Feltros: quantos (0–3)", Vector) = (0, 0, 0, 0)
        _Felt0 ("Feltro 0: x, y, largura, altura (px da mesa)", Vector) = (0, 0, 0, 0)
        _Felt1 ("Feltro 1", Vector) = (0, 0, 0, 0)
        _Felt2 ("Feltro 2", Vector) = (0, 0, 0, 0)
        _Box ("Caixa de vidros: desenhar o fundo (0/1)", Vector) = (0, 0, 0, 0)
        [NoScaleOffset] _ShineMask ("Traço do brilho da rede, cobertura no alfa (J ± 40)", 2D) = "clear" {}
        _Shine ("Brilho da rede: x desenhar (0/1), y redeBrilho", Vector) = (0, 0, 0, 0)
        [NoScaleOffset] _RingMask ("Anéis do radial: R contorno dos outros, G e B preenchimento e traço do ativo (J ± 40)", 2D) = "black" {}
        _Rings ("Anéis do radial: x desenhar (0/1), y alfa do preenchimento, z alfa do traço, w alfa do contorno", Vector) = (0, 0, 0, 0)
        [NoScaleOffset] _V10Lead ("Chumbo v10 das encaixadas: R traço, G alma, B brilho (J ± 40)", 2D) = "black" {}
        [NoScaleOffset] _V10Frame ("Perfil em U da moldura v10: R traço, G alma, B brilho (J ± 40)", 2D) = "black" {}
        _V10 ("Chumbo v10: x encaixadas (0/1), y moldura (0/1), z alfa do brilho das encaixadas, w o da moldura", Vector) = (0, 0, .16, .14)
        [NoScaleOffset] _CompleteArt ("Mesa completa: o vitral inteiro, alfa reto", 2D) = "clear" {}
        [NoScaleOffset] _CompleteBloom ("Mesa completa: o florescer, alfa reto (retângulo do vitral + margem)", 2D) = "clear" {}
        _Complete ("Mesa completa: x alfa do vitral, y alfa do florescer, z margem do florescer (px da mesa)", Vector) = (0, 0, 60, 0)
        [NoScaleOffset] _TemplateMask ("Referência: R contorno das peças de vidro, 2 px (J ± 40)", 2D) = "black" {}
        _Reference ("Referência no tabuleiro: x alfa do vitral (,25), y alfa do contorno (,5)", Vector) = (0, 0, 0, 0)
        _CompleteRect ("Mesa completa: retângulo do vitral x, y, largura, altura (px da mesa)", Vector) = (0, 0, 1, 1)
        _BoxRect ("Caixa de vidros: x, y, largura, altura (px da mesa)", Vector) = (1396, 380, 300, 300)
        _Silhouette ("Silhueta: visível (0/1); peças soltas: há (0/1); tapetes (0/1); peças na mão em camada própria (0/1)", Vector) = (0, 0, 0, 0)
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
            TEXTURE2D(_LooseHeld); TEXTURE2D(_LooseMultiply); TEXTURE2D(_LooseScreen);
            TEXTURE2D(_Mats); SAMPLER(sampler_Mats);
            TEXTURE2D(_PlacedLead); SAMPLER(sampler_PlacedLead);
            TEXTURE2D(_ShineMask); SAMPLER(sampler_ShineMask);
            TEXTURE2D(_RingMask); SAMPLER(sampler_RingMask);
            TEXTURE2D(_V10Lead); SAMPLER(sampler_V10Lead);
            TEXTURE2D(_V10Frame);
            TEXTURE2D(_CompleteArt); SAMPLER(sampler_CompleteArt);
            TEXTURE2D(_CompleteBloom); SAMPLER(sampler_CompleteBloom);
            TEXTURE2D(_TemplateMask);

            CBUFFER_START(UnityPerMaterial)
            float4 _Cam;
            float4 _Light;
            float4 _Silhouette;
            float4 _Layers;
            float4 _Sheen;
            float4 _Sheen2;
            float4 _Lead;
            float4 _Felts, _Felt0, _Felt1, _Felt2;
            float4 _Box, _BoxRect;
            float4 _Shine;
            float4 _Rings;
            float4 _Complete, _CompleteRect;
            float4 _Reference;
            float4 _V10;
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

            // Sombra gaussiana de um retângulo arredondado (lower a upper, raio corner, desvio sigma) no ponto p: a
            // integral exata em x e quatro amostras em y (Evan Wallace, Fast rounded rectangle shadows).
            float2 Erf2(float2 x)
            {
                float2 s = sign(x), a = abs(x);
                x = 1 + (0.278393 + (0.230389 + 0.078108 * (a * a)) * a) * a;
                x *= x;
                return s - s / (x * x);
            }

            float BoxShadowX(float x, float y, float sigma, float corner, float2 halfSize)
            {
                float delta = min(halfSize.y - corner - abs(y), 0);
                float curved = halfSize.x - corner + sqrt(max(0, corner * corner - delta * delta));
                float2 integral = .5 + .5 * Erf2((x + float2(-curved, curved)) * (sqrt(.5) / sigma));
                return integral.y - integral.x;
            }

            float RoundedBoxShadow(float2 lower, float2 upper, float2 p, float sigma, float corner)
            {
                float2 center = (lower + upper) * .5, halfSize = (upper - lower) * .5;
                p -= center;
                float low = p.y - halfSize.y, high = p.y + halfSize.y;
                float start = clamp(-3 * sigma, low, high), end = clamp(3 * sigma, low, high);
                float step = (end - start) / 4, y = start + step * .5, v = 0;
                for (int k = 0; k < 4; k++)
                {
                    v += BoxShadowX(p.x, p.y - y, sigma, corner, halfSize)
                        * exp(-y * y / (2 * sigma * sigma)) / (sqrt(2 * PI) * sigma) * step;
                    y += step;
                }
                return v;
            }

            // O ponto mais perto num trecho reto do contorno: distância e comprimento de arco desde o começo do caminho.
            void PathSegment(float2 q, float2 a, float2 b, float start, inout float dist, inout float s)
            {
                float2 ab = b - a;
                float len = max(length(ab), 1e-6);
                float t = clamp(dot(q - a, ab) / (len * len), 0, 1);
                float dd = length(q - (a + ab * t));
                if (dd < dist) { dist = dd; s = start + t * len; }
            }

            // O mesmo num quarto de círculo de centro c e raio r, do ângulo a0 a a0 + pi/2.
            void PathArc(float2 q, float2 c, float r, float a0, float start, inout float dist, inout float s)
            {
                float rel = atan2(q.y - c.y, q.x - c.x) - a0;
                rel -= 2 * PI * floor(rel / (2 * PI));
                rel = rel > PI * 1.25 ? 0 : min(rel, PI * .5);
                float dd = length(q - (c + r * float2(cos(a0 + rel), sin(a0 + rel))));
                if (dd < dist) { dist = dd; s = start + rel * r; }
            }

            // Distância de p ao contorno do retângulo arredondado rc (x, y, largura, altura) de raio r e o comprimento
            // de arco até o ponto mais perto, a partir de (x + r, y) no sentido horário, como o caminho do roundRect.
            void RoundRectPath(float2 p, float4 rc, float r, out float dist, out float s)
            {
                float2 q = p - rc.xy;
                float w = rc.z, h = rc.w, lw = w - 2 * r, lh = h - 2 * r, arc = .5 * PI * r;
                dist = 1e9;
                s = 0;
                PathSegment(q, float2(r, 0), float2(w - r, 0), 0, dist, s);
                PathArc(q, float2(w - r, r), r, -.5 * PI, lw, dist, s);
                PathSegment(q, float2(w, r), float2(w, h - r), lw + arc, dist, s);
                PathArc(q, float2(w - r, h - r), r, 0, lw + arc + lh, dist, s);
                PathSegment(q, float2(w - r, h), float2(r, h), lw + 2 * arc + lh, dist, s);
                PathArc(q, float2(r, h - r), r, .5 * PI, 2 * lw + 2 * arc + lh, dist, s);
                PathSegment(q, float2(0, h - r), float2(0, r), 2 * lw + 3 * arc + lh, dist, s);
                PathArc(q, float2(r, r), r, PI, 2 * lw + 3 * arc + 2 * lh, dist, s);
            }

            // HTML: _desenharFeltro, no canvas do fundo com a câmera: a sombra (0, 0, 0, ,45) com shadowBlur 16 e
            // shadowOffsetY 6 em px do canvas (a sombra não segue a escala), o retângulo arredondado (raio 16) com o
            // gradiente #D9CBB0 a #C9B898 de cima para baixo e o tracejado [6, 6] de 1,5 px (120, 96, 64, ,45) 7 px
            // para dentro, raio 11. world e d são o ponto em px da mesa e do canvas.
            // Distância com sinal do ponto p ao retângulo arredondado r (x, y, largura, altura) de raio radius.
            float SdRoundRect(float2 p, float4 r, float radius)
            {
                float2 q = abs(p - (r.xy + r.zw / 2)) - (r.zw / 2 - radius);
                return length(max(q, 0)) + min(max(q.x, q.y), 0) - radius;
            }

            // HTML: _desenharCaixaVidros "fundo": a sombra (20, 12, 8, ,4) sem desfoque, 6 px para os lados e 8 para
            // baixo, raio 14; a caixa #5A3E2E de raio 12 com o traço #2A1C14 de 3 px; o fundo #3E2A20 14 px para dentro.
            // aa é o px do canvas em px da mesa.
            float3 BoxBottom(float3 c, float2 world, float aa)
            {
                float4 b = _BoxRect;
                c = Over(c, float3(20, 12, 8) / 255,
                    .4 * saturate(.5 - SdRoundRect(world, float4(b.x - 6, b.y + 8, b.z + 12, b.w + 8), 14) / aa));
                float d = SdRoundRect(world, b, 12);
                c = Over(c, float3(90, 62, 46) / 255, saturate(.5 - d / aa));
                c = Over(c, float3(42, 28, 20) / 255, saturate(.5 - (abs(d) - 1.5) / aa));
                return Over(c, float3(62, 42, 32) / 255,
                    saturate(.5 - SdRoundRect(world, float4(b.xy + 14, b.zw - 28), 0) / aa));
            }

            float3 Felt(float3 c, float4 f, float2 world, float2 d, float2 t, float z, float pxr)
            {
                float zp = z * pxr;
                float2 lower = (f.xy * z + t) * pxr;
                float2 upper = lower + f.zw * zp;
                float shadow = RoundedBoxShadow(lower + float2(0, 6), upper + float2(0, 6), d, 8, 16 * zp);
                c = Over(c, 0, .45 * shadow);
                float g = saturate((world.y - f.y) / f.w);
                c = Over(c, lerp(float3(217, 203, 176), float3(201, 184, 152), g) / 255,
                    RoundRect(world, f, 16, 1 / zp));
                float dist, s;
                RoundRectPath(world, float4(f.xy + 7, f.zw - 14), 11, dist, s);
                float m = s - 12 * floor(s / 12);
                float dash = m < 6 ? saturate(min(m, 6 - m) * zp + .5) : saturate(.5 - min(m - 6, 12 - m) * zp);
                float stroke = saturate((.75 - dist) * zp + .5);
                return Over(c, float3(120, 96, 64) / 255, .45 * stroke * dash);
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
                // HTML: _desenharFundo, acesso.contraste_ui: a madeira mais clara.
                c = Over(c, float3(236, 226, 206) / 255, .28 * _Light.z);

                // Os feltros sob as tiras de chumbo (HTML: _desenharFundo, depois da luz do tampo).
                float2 feltWorld = (canvas - t) / z;
                for (int fk = 0; fk < (int)_Felts.x; fk++)
                    c = Felt(c, fk == 0 ? _Felt0 : fk == 1 ? _Felt1 : _Felt2, feltWorld, d, t, z, pxr);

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
                bool inLayers = all(lb >= 0) && all(lb <= 1);
                float2 luv = ImageUv(lb);

                // D08 · HTML: _desenharFundo com refModo "mesa", depois do tabuleiro: o vitral inteiro (j1) a ,25 em
                // (ox, oy, W·s, H·s) e, no chumbo e na estrutura, o pathGabarito em rgba(38,36,44,,5), 2 px.
                if (_Reference.x > 0)
                {
                    float2 rb = (world - _CompleteRect.xy) / _CompleteRect.zw;
                    if (all(rb >= 0) && all(rb <= 1))
                    {
                        float4 ra = SAMPLE_TEXTURE2D(_CompleteArt, sampler_CompleteArt, ImageUv(rb));
                        c = Over(c, ra.rgb, ra.a * _Reference.x);
                    }
                }
                float tpl = _Reference.y > 0 && inLayers ? SAMPLE_TEXTURE2D(_TemplateMask, sampler_RingMask, luv).r : 0;
                c = Over(c, float3(38, 36, 44) / 255, _Reference.y * tpl);

                // HTML: _desenharFundo, por último no fundo: o contorno das peças dos anéis que não são o ativo,
                // rgba(90,70,50,,28), 1 px.
                float3 ring = _Rings.x > .5 && inLayers ? SAMPLE_TEXTURE2D(_RingMask, sampler_RingMask, luv).rgb : 0;
                c = Over(c, float3(90, 70, 50) / 255, _Rings.w * ring.r);
                if (_Layers.x > .5 && inLayers)
                {
                    float4 glow = SAMPLE_TEXTURE2D(_PlacedGlow, sampler_PlacedGlass, luv);
                    c = c * (1 - glow.a * _Layers.y) + glow.rgb * _Layers.y;
                    float4 g = SAMPLE_TEXTURE2D(_PlacedGlass, sampler_PlacedGlass, luv);
                    c = Over(c, g.rgb, g.a);
                }
                if (_V10.y > .5 && inLayers)
                {
                    // gw10_chumbo: o chumbo das encaixadas (gw10_traco: O6, #4B4954 e o brilho branco) e o perfil em U da
                    // moldura na silhueta, depois do vidro e antes do bloom.
                    float3 O6 = float3(38, 36, 44) / 255, leadCore = float3(75, 73, 84) / 255;
                    if (_V10.x > .5)
                    {
                        float3 l = SAMPLE_TEXTURE2D(_V10Lead, sampler_V10Lead, luv).rgb;
                        c = Over(c, O6, l.r);
                        c = Over(c, leadCore, l.g);
                        c = Over(c, 1, _V10.z * l.b);
                    }
                    float3 f = SAMPLE_TEXTURE2D(_V10Frame, sampler_V10Lead, luv).rgb;
                    c = Over(c, O6, f.r);
                    c = Over(c, leadCore, f.g);
                    c = Over(c, 1, _V10.w * f.b);
                }
                if (_Layers.x > .5 && inLayers)
                {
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
                if (_Lead.x > .5 && inLayers)
                {
                    // gwChumboRel: a camada do chumbo com o relevo, depois do bloom e do brilho.
                    float4 lead = SAMPLE_TEXTURE2D(_PlacedLead, sampler_PlacedLead, luv);
                    c = c * (1 - lead.a) + lead.rgb;
                }

                // HTML: desenhar com completo: o vitral inteiro em (ox, oy, W·s, H·s) com K2(tCompleto / ,6) e, com a
                // mesa acesa, o florescer em screen na margem de 60 px com min(,42, ,42·acesa).
                if (_Complete.x > 0)
                {
                    float2 ab = (world - _CompleteRect.xy) / _CompleteRect.zw;
                    if (all(ab >= 0) && all(ab <= 1))
                    {
                        float4 art = SAMPLE_TEXTURE2D(_CompleteArt, sampler_CompleteArt, ImageUv(ab));
                        c = Over(c, art.rgb, art.a * _Complete.x);
                    }
                    if (_Complete.y > 0)
                    {
                        float2 bb = (world - (_CompleteRect.xy - _Complete.z)) / (_CompleteRect.zw + 2 * _Complete.z);
                        if (all(bb >= 0) && all(bb <= 1))
                        {
                            float4 bl = SAMPLE_TEXTURE2D(_CompleteBloom, sampler_CompleteBloom, ImageUv(bb));
                            float a = bl.a * _Complete.y;
                            c = c * (1 - a) + (c + bl.rgb - c * bl.rgb) * a;
                        }
                    }
                }

                // HTML: desenhar, depois das camadas: o anel ativo preenchido de rgba(255,214,120,,1 + ,08·m) e
                // contornado de rgba(214,150,40,,55 + ,25·m) em 2,5 px.
                c = Over(c, float3(255, 214, 120) / 255, _Rings.y * ring.g);
                c = Over(c, float3(214, 150, 40) / 255, _Rings.z * ring.b);

                // O fundo da caixa de vidros, fechada ou abrindo (HTML: desenhar, antes das soltas).
                if (_Box.x > .5) c = BoxBottom(c, world, 1 / (z * pxr));

                // HTML: _brilhoRede, somado (lighter): o traço de todas as linhas das tiras com o gradiente de x
                // t − 160 a t + 160, t = J.x + J.w·(redeBrilho·1,3 − ,15), paradas (255, 214, 120, 0),
                // (255, 220, 140, ,9) e (255, 214, 120, 0); fora do gradiente vale a cor da ponta, transparente.
                if (_Shine.x > .5 && inLayers)
                {
                    float m = SAMPLE_TEXTURE2D(_ShineMask, sampler_ShineMask, luv).a;
                    float u = saturate((world.x - (J.x + J.z * (_Shine.y * 1.3 - .15) - 160)) / 320);
                    float4 g = u < .5
                        ? lerp(float4(255, 214, 120, 0), float4(255, 220, 140, .9 * 255), u * 2)
                        : lerp(float4(255, 220, 140, .9 * 255), float4(255, 214, 120, 0), u * 2 - 1);
                    c = min(1, c + g.rgb / 255 * (g.a / 255) * m);
                }

                // D08 · os tapetes dos montes (HTML: _desenharTapetes, depois das camadas e antes das soltas). O UI
                // Toolkit grava a camada em sRGB e a lê em linear: volta ao sRGB, onde a mesa compõe.
                if (_Silhouette.z > .5)
                {
                    float4 mt = SAMPLE_TEXTURE2D_LOD(_Mats, sampler_Mats, ImageUv(d / size), 0);
                    #if !defined(UNITY_COLORSPACE_GAMMA)
                    if (mt.a > 0) mt.rgb = LinearToSRGB(saturate(mt.rgb / mt.a)) * mt.a;
                    #endif
                    c = c * (1 - mt.a) + mt.rgb;
                }

                // As peças soltas (HTML: desenhar, depois das camadas e dos tapetes): a camada na tela, pré-multiplicada.
                if (_Silhouette.y > .5)
                {
                    float4 lo = SAMPLE_TEXTURE2D_LOD(_Loose, sampler_Loose, ImageUv(d / size), 0);
                    c = c * (1 - lo.a) + lo.rgb;
                    // D04 · a luz colorida das peças na mão (HTML: lt, multiply dentro do tabuleiro e screen fora) e,
                    // por cima, as peças na mão.
                    if (_Silhouette.w > .5)
                    {
                        float2 uv = ImageUv(d / size);
                        c *= SAMPLE_TEXTURE2D_LOD(_LooseMultiply, sampler_Loose, uv, 0).rgb;
                        float3 sc = SAMPLE_TEXTURE2D_LOD(_LooseScreen, sampler_Loose, uv, 0).rgb;
                        c = c + sc * (1 - c);
                        float4 h = SAMPLE_TEXTURE2D_LOD(_LooseHeld, sampler_Loose, uv, 0);
                        c = c * (1 - h.a) + h.rgb;
                    }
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
