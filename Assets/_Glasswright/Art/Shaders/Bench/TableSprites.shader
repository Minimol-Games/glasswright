// D13 · as peças soltas da mesa (HTML: _desenharPeca): cada passo (sombra, espessura, relevo, verso, brilho) é um
// pedaço de malha já transformado na CPU (translate, rotate, scale do canvas) em px do canvas da camada, com o px da
// fonte em cada vértice. A camada sai em alfa pré-multiplicado, nos bytes sRGB crus como o canvas mistura; os passos
// vão na ordem do HTML, então a ordem dos triângulos é a ordem do desenho.
// Mix monta a arte "mistura" das peças fora do tabuleiro (HTML: ftq_mix): a apagada e, por cima, a acesa com ,4.
// LeadHalf e LeadRelief fazem o relevo da camada das tiras de chumbo encaixadas (HTML: gwGerarChumbo): a camada em
// meia resolução (desfocada depois pelo WindowArtBack) e a composição da sombra deslocada, da camada e do realce.
// A sujeira das peças (D03, HTML: e0.desenharOverlay) e o brilho da peça recém-limpa (limpaBrilho) são passos da
// mesma camada: a sujeira compõe a apagada, a textura do tipo, o úmido e o brilho das células limpas pela máscara.
// BoxLid desenha a tampa da caixa de vidros do corte de estrutura (HTML: _desenharCaixaVidros "tampa") na camada das
// soltas, depois das peças paradas e antes da arrastada.
Shader "Glasswright/Bench/TableSprites"
{
    Properties
    {
        _LitFloor ("Alfa da acesa na mistura", Float) = 0.4
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    // 0 sombra, 1 espessura, 2 relevo A, 3 relevo B, 4 verso, 5 arte acesa no lugar (máscara do brilho), 6 folha das
    // tiras de chumbo, 7 arte apagada no lugar (debaixo da sujeira). No relevo do chumbo: 0 a camada das tiras, 1 a
    // sombra em meia resolução (pré-multiplicadas).
    TEXTURE2D(_Src0); TEXTURE2D(_Src1); TEXTURE2D(_Src2); TEXTURE2D(_Src3); TEXTURE2D(_Src4); TEXTURE2D(_Src5);
    TEXTURE2D(_Src6); TEXTURE2D(_Src7); TEXTURE2D(_Src8); TEXTURE2D(_Src9); TEXTURE2D(_Src10);
    float4 _SrcSize0, _SrcSize1, _SrcSize2, _SrcSize3, _SrcSize4, _SrcSize5, _SrcSize6, _SrcSize7,
        _SrcSize8, _SrcSize9, _SrcSize10; // largura e altura
    // As máscaras da sujeira (32 × 32 por peça, empilhadas; r sujeira, g úmido, b brilho) e as texturas dos cinco
    // tipos (HTML: Lc; poeira, fuligem, musgo, sal, cera; 192 × 192, repetidas).
    TEXTURE2D(_DirtMask);
    TEXTURE2D(_Dirt0); TEXTURE2D(_Dirt1); TEXTURE2D(_Dirt2); TEXTURE2D(_Dirt3); TEXTURE2D(_Dirt4);
    TEXTURE2D(_MixLit); TEXTURE2D(_MixUnlit);

    CBUFFER_START(UnityPerMaterial)
    float _LitFloor;
    float4 _LeadRelief;    // xy: deslocamento da sombra (px da camada); zw: deslocamento do realce (px inteiros)
    float4 _LeadHalfScale; // xy: px da fonte por px do destino entre a camada e a meia resolução
    float4 _Lid;           // x: opacidade da tampa, y: quanto ela subiu (px da mesa)
    float4 _LidCam;        // x: zoom, yz: deslocamento da câmera (px lógicos), w: px do canvas por px lógico
    float4 _BoxRect;       // a caixa de vidros: x, y, largura, altura (px da mesa)
    CBUFFER_END

    struct Attributes
    {
        float3 positionOS : POSITION;
        float4 uv : TEXCOORD0;      // xy: px da fonte; zw: px no sprite do brilho
        float4 draw : TEXCOORD1;    // x: fonte, y: alfa, z: 0 source-over, 1 brilho, 2 somado, 3 sujeira; w: máscara
        float4 gradient : TEXCOORD2; // pontas do gradiente do brilho no sprite do brilho
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float4 uv : TEXCOORD0;
        nointerpolation float4 draw : TEXCOORD1;
        nointerpolation float4 gradient : TEXCOORD2;
        float2 canvasPos : TEXCOORD3;
    };

    Varyings Vert(Attributes input)
    {
        Varyings o;
        float3 world = TransformObjectToWorld(input.positionOS);
        o.positionCS = TransformWorldToHClip(world);
        o.canvasPos = world.xy;
        o.uv = input.uv;
        o.draw = input.draw;
        o.gradient = input.gradient;
        return o;
    }

    // O pixel p (y para baixo) da fonte, pré-multiplicado; fora dela é transparente.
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

    float4 Source(int index, float2 p)
    {
        if (index == 0) return BilinearP(_Src0, _SrcSize0.xy, p);
        if (index == 1) return BilinearP(_Src1, _SrcSize1.xy, p);
        if (index == 2) return BilinearP(_Src2, _SrcSize2.xy, p);
        if (index == 3) return BilinearP(_Src3, _SrcSize3.xy, p);
        if (index == 4) return BilinearP(_Src4, _SrcSize4.xy, p);
        if (index == 5) return BilinearP(_Src5, _SrcSize5.xy, p);
        if (index == 7) return BilinearP(_Src7, _SrcSize7.xy, p);
        if (index == 8) return BilinearP(_Src8, _SrcSize8.xy, p); // D04 · a sombra da peça erguida (ct)
        if (index == 9) return BilinearP(_Src9, _SrcSize9.xy, p); // D04 · a luz colorida da peça erguida (lt)
        if (index == 10) return BilinearP(_Src10, _SrcSize10.xy, p); // D04 · a sombra da tira erguida (ct)
        return BilinearP(_Src6, _SrcSize6.xy, p);
    }

    // A máscara da peça (faixa slot) esticada ao sprite, bilinear e presa na borda (HTML: drawImage(d, 0, 0, r, s)).
    float4 DirtMaskAt(int slot, float2 p)
    {
        float2 q = clamp(p - 0.5, 0, 31);
        int2 c = int2(floor(q));
        float2 f = q - c;
        int2 d = min(c + 1, 31);
        // A linha 0 da textura fica embaixo; a faixa slot começa na linha 32 · slot de cima.
        uint w, h;
        _DirtMask.GetDimensions(w, h);
        int top = int(h) - 1 - 32 * slot;
        float4 a = LOAD_TEXTURE2D(_DirtMask, int2(c.x, top - c.y));
        float4 b = LOAD_TEXTURE2D(_DirtMask, int2(d.x, top - c.y));
        float4 e = LOAD_TEXTURE2D(_DirtMask, int2(c.x, top - d.y));
        float4 g = LOAD_TEXTURE2D(_DirtMask, int2(d.x, top - d.y));
        return lerp(lerp(a, b, f.x), lerp(e, g, f.x), f.y);
    }

    float4 DirtLoad(int kind, int2 p)
    {
        p = (p % 192 + 192) % 192;
        int2 t = int2(p.x, 191 - p.y);
        float4 c;
        if (kind == 1) c = LOAD_TEXTURE2D(_Dirt1, t);
        else if (kind == 2) c = LOAD_TEXTURE2D(_Dirt2, t);
        else if (kind == 3) c = LOAD_TEXTURE2D(_Dirt3, t);
        else if (kind == 4) c = LOAD_TEXTURE2D(_Dirt4, t);
        else c = LOAD_TEXTURE2D(_Dirt0, t);
        return float4(c.rgb * c.a, c.a);
    }

    // A textura do tipo repetida, bilinear na cor pré-multiplicada (HTML: createPattern(Lc(tipo), "repeat")).
    float4 DirtPattern(int kind, float2 p)
    {
        float2 q = p - 0.5;
        int2 i = int2(floor(q));
        float2 f = q - i;
        float4 a = DirtLoad(kind, i), b = DirtLoad(kind, i + int2(1, 0));
        float4 c = DirtLoad(kind, i + int2(0, 1)), d = DirtLoad(kind, i + int2(1, 1));
        return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
    }

    // HTML: o gradiente do úmido de (0, 0) a (r, s), com as paradas em alfa reto.
    float4 WetGradient(float t)
    {
        float4 c0 = float4(20, 28, 40, .22 * 255) / 255, c1 = float4(1, 1, 1, .20), c2 = float4(1, 1, 1, .08);
        float4 c3 = float4(20, 28, 40, .26 * 255) / 255;
        float4 c = t < .45 ? lerp(c0, c1, t / .45) : t < .55 ? lerp(c1, c2, (t - .45) / .1) : lerp(c2, c3, (t - .55) / .45);
        return float4(c.rgb * c.a, c.a);
    }

    // HTML: e0.desenharOverlay, tudo em alfa pré-multiplicado no px do sprite da peça: com a mesa acesa a apagada
    // recortada pela sujeira (destination-in); por cima a textura do tipo, na escala max(,6, k · ,9), recortada pela
    // sujeira; o gradiente do úmido recortado pelo úmido; somado (lighter, ,55) a acesa recortada pelo brilho; e no fim
    // tudo recortado pela peça (destination-in com a acesa).
    float4 DirtFrag(Varyings i)
    {
        int slot = (int)round(i.draw.w);
        float2 size = i.gradient.xy;
        float2 sp = i.uv.zw;
        int code = (int)round(i.gradient.w);
        int kind = code % 8, flags = code / 8;
        float4 m = DirtMaskAt(slot, sp / size * 32);
        float4 o = 0;
        if (flags & 1) o = BilinearP(_Src7, _SrcSize7.xy, i.uv.xy) * m.r;
        float4 t = DirtPattern(kind, sp / i.gradient.z) * m.r;
        o = t + o * (1 - t.a);
        if (flags & 2)
        {
            float4 w = WetGradient(saturate(dot(sp, size) / dot(size, size))) * m.g;
            o = w + o * (1 - w.a);
        }
        float4 lit = BilinearP(_Src5, _SrcSize5.xy, i.uv.xy);
        if (flags & 4) o = min(1, o + lit * m.b * .55);
        return o * lit.a * i.draw.y;
    }

    float4 SpriteFrag(Varyings i) : SV_Target
    {
        int mode = (int)round(i.draw.z);
        if (mode == 3) return DirtFrag(i);
        float4 c = Source((int)round(i.draw.x), i.uv.xy);
        float alpha = i.draw.y;
        if (mode == 0) return c * alpha;
        // HTML: limpaBrilho, a acesa somada (lighter); como no brilho, o alfa da camada fica (a peça é opaca).
        if (mode == 2) return float4(c.rgb * alpha, 0);
        // HTML: gwBrilho, gradiente (255, 248, 228) de alfa 0 → 1 → 0 entre as pontas, recortado pela peça
        // (destination-in) e somado (lighter). A soma não mexe no alfa da camada: debaixo dela a peça é opaca.
        float2 d = i.gradient.zw - i.gradient.xy;
        float t = saturate(dot(i.uv.zw - i.gradient.xy, d) / max(dot(d, d), 1e-6));
        float g = 1 - abs(2 * t - 1);
        return float4(float3(255, 248, 228) / 255 * g * c.a * alpha, 0);
    }

    // D04 · a luz colorida da peça erguida (HTML: lt com multiply ou screen). Multiply: o fator 1 − a + a·cor, que a
    // camada (limpa em branco) multiplica, passo a passo como o canvas; screen: a·cor, que a camada (limpa em preto)
    // junta com 1 − (1 − d)(1 − s). Quem compõe a mesa aplica as duas entre as peças paradas e as da mão.
    float4 MultiplyFrag(Varyings i) : SV_Target
    {
        float4 c = Source((int)round(i.draw.x), i.uv.xy) * i.draw.y;
        return float4(1 - c.a + c.rgb, 1);
    }

    float4 ScreenFrag(Varyings i) : SV_Target
    {
        float4 c = Source((int)round(i.draw.x), i.uv.xy) * i.draw.y;
        return float4(c.rgb, 0);
    }

    // O pixel p (y para baixo) de uma textura já pré-multiplicada; fora dela é transparente.
    float4 LoadRaw(Texture2D t, float2 size, int2 p)
    {
        int2 s = int2(size);
        if (any(p < 0) || any(p >= s)) return 0;
        return LOAD_TEXTURE2D(t, int2(p.x, s.y - 1 - p.y));
    }

    float4 BilinearRaw(Texture2D t, float2 size, float2 p)
    {
        float2 q = p - 0.5;
        int2 i = int2(floor(q));
        float2 f = q - i;
        float4 a = LoadRaw(t, size, i), b = LoadRaw(t, size, i + int2(1, 0));
        float4 c = LoadRaw(t, size, i + int2(0, 1)), d = LoadRaw(t, size, i + int2(1, 1));
        return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
    }

    // HTML: gwGerarChumbo, drawImage(camada, 0, 0, hw, hh): a camada reduzida, bilinear.
    float4 LeadHalfFrag(Varyings i) : SV_Target
    {
        return BilinearRaw(_Src0, _SrcSize0.xy, i.canvasPos * _LeadHalfScale.xy);
    }

    // HTML: gwGerarChumbo: a sombra (source-in (6, 3, 1, ,62)) esticada de volta e deslocada (2q, 3q), a camada por
    // cima e o realce (source-in (255, 250, 236, ,5), destination-out da camada deslocada), tudo pré-multiplicado.
    float4 LeadReliefFrag(Varyings i) : SV_Target
    {
        int2 p = int2(floor(i.canvasPos));
        float4 layer = LoadRaw(_Src0, _SrcSize0.xy, p);
        float sa = BilinearRaw(_Src1, _SrcSize1.xy, (i.canvasPos - _LeadRelief.xy) * _LeadHalfScale.xy).a * .62;
        float4 c = layer + float4(float3(6, 3, 1) / 255 * sa, sa) * (1 - layer.a);
        float ha = .5 * layer.a * (1 - LoadRaw(_Src0, _SrcSize0.xy, p - int2(_LeadRelief.zw)).a);
        return float4(float3(255, 250, 236) / 255 * ha, ha) + c * (1 - ha);
    }

    float4 MixFrag(Varyings i) : SV_Target
    {
        int2 p = int2(floor(i.canvasPos));
        float4 u = LoadP(_MixUnlit, _SrcSize0.xy, p);
        float4 l = LoadP(_MixLit, _SrcSize0.xy, p);
        float4 m = l * _LitFloor + u * (1 - l.a * _LitFloor);
        return float4(m.a > 0 ? m.rgb / m.a : 0, m.a); // alfa reto, como as outras texturas da arte
    }
    // Distância com sinal do ponto p ao retângulo arredondado r (x, y, largura, altura) de raio radius.
    float SdRoundRect(float2 p, float4 r, float radius)
    {
        float2 q = abs(p - (r.xy + r.zw / 2)) - (r.zw / 2 - radius);
        return length(max(q, 0)) + min(max(q.x, q.y), 0) - radius;
    }

    // HTML: _desenharCaixaVidros "tampa": com globalAlpha 1 − K2(r) e subida K2(r)·40, quatro ripas de raio 5, 8 px
    // para dentro dos lados, a partir de 18 px do topo, cada uma (h − 36)/4 − 14 de altura, #62442F e #6A4A36
    // alternadas, com o traço #2A1C14 de 2 px. Cada fill e cada stroke leva o alfa à parte, como no canvas.
    float4 BoxLidFrag(Varyings i) : SV_Target
    {
        float aa = 1 / (_LidCam.x * _LidCam.w);
        float2 p = (i.canvasPos / _LidCam.w - _LidCam.yz) / _LidCam.x + float2(0, _Lid.y);
        float4 b = _BoxRect;
        float step = (b.w - 36) / 4;
        float4 o = 0;
        for (int k = 0; k < 4; k++)
        {
            float d = SdRoundRect(p, float4(b.x + 8, b.y + 18 + k * step, b.z - 16, step - 14), 5);
            float3 fill = ((k & 1) ? float3(106, 74, 54) : float3(98, 68, 47)) / 255;
            float a = _Lid.x * saturate(.5 - d / aa);
            o = o * (1 - a) + float4(fill * a, a);
            a = _Lid.x * saturate(.5 - (abs(d) - 1) / aa);
            o = o * (1 - a) + float4(float3(42, 28, 20) / 255 * a, a);
        }
        return o;
    }

    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Name "Sprites"
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment SpriteFrag
            ENDHLSL
        }

        Pass
        {
            Name "Mix"
            Blend One Zero
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment MixFrag
            ENDHLSL
        }

        Pass
        {
            Name "LeadHalf"
            Blend One Zero
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment LeadHalfFrag
            ENDHLSL
        }

        Pass
        {
            Name "LeadRelief"
            Blend One Zero
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment LeadReliefFrag
            ENDHLSL
        }

        Pass
        {
            Name "BoxLid"
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment BoxLidFrag
            ENDHLSL
        }

        Pass
        {
            Name "Multiply"
            Blend Zero SrcColor, Zero One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment MultiplyFrag
            ENDHLSL
        }

        Pass
        {
            Name "Screen"
            Blend OneMinusDstColor One, Zero One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment ScreenFrag
            ENDHLSL
        }
    }
}
