// GlassWright · LookDev (M04) · compositor "Contorno • gravura" do Blender (GlassWright_33_Guache.blend, cena "04 • Jogo"),
// portado nó a nó para a cena de estudo. Ordem do Blender (tudo em linear de cena, antes do view transform):
//   A: HP • Luz de manhã (AOV.B) -> Contorno • sépia (silhuetas por profundidade + quinas por normal, pesadas pelo AOV)
//   Bloom • vitrais (Glare Bloom) sobre A
//   B: HP • Tinta de noz -> Traço a nanquim (dilatações 1/2/3/5 px, ruído "Quebras de pincel", luz sobre a linha)
//      -> Massas de sombra -> Névoa -> exposição -> AgX · Medium High Contrast (LUT 3D gerado pelo próprio Blender)
// Parâmetros: GwCompositorVolume (Volume da cena de estudo). Raios em pixels valem para 1224 px de altura (escala _GW_Px).
Shader "Hidden/Glasswright/LookDev/GW_Compositor"
{
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
    #include "GW_GuacheNoise.hlsl"

    TEXTURE2D(_GW_Depth); TEXTURE2D(_GW_Normals); TEXTURE2D(_GW_Aov); TEXTURE2D(_GW_Orig); TEXTURE2D(_GW_Bloom);
    TEXTURE3D(_GW_Lut); SAMPLER(sampler_GW_Lut);
    float4 _GW_Size;          // w, h, 1/w, 1/h do alvo em resolução cheia
    float _GW_Px;             // escala dos raios (altura / 1224)
    float4 _GW_Edge;          // limiar prof., peso prof., limiar normal, peso normal
    float4 _GW_Edge2;         // limite das quinas, força do traço, HP peso por peça, liga
    float4 _GW_Sepia; float4 _GW_Morning; float4 _GW_Walnut;
    float4 _GW_Ink;           // rgb cor do nanquim, a intensidade
    float4 _GW_InkOn;         // x liga traço, y amostras fixas (M08)
    float4 _GW_Shadow;        // a (−3,15), b (1,04), mistura (0,72), liga
    float4 _GW_ShadowCol; float4 _GW_Plum;
    float4 _GW_Fog;           // início, alcance, força, liga
    float4 _GW_FogCol;
    float4 _GW_Bloom1;        // limiar, suavidade, máximo, força
    float4 _GW_Bloom2;        // saturação, liga, níveis, -
    float4 _GW_BloomTint;
    float4 _GW_Tone;          // exposição (stops), liga AgX, log min, log max
    float4 _GW_BloomTexel;    // texel da fonte do passo de bloom (1/w, 1/h)

    float EyeDepth(int2 p)
    {
        p = clamp(p, int2(0, 0), int2(_GW_Size.xy) - 1);
        return LinearEyeDepth(LOAD_TEXTURE2D(_GW_Depth, p).r, _ZBufferParams);
    }
    float3 NormalAt(int2 p) { p = clamp(p, int2(0, 0), int2(_GW_Size.xy) - 1); return LOAD_TEXTURE2D(_GW_Normals, p).xyz; }
    float3 OrigAt(int2 p) { p = clamp(p, int2(0, 0), int2(_GW_Size.xy) - 1); return LOAD_TEXTURE2D(_GW_Orig, p).rgb; }
    float Lum709(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }
    float MapR(float x, float a, float b, float c, float d) { return gw_map_range(x, a, b, c, d); }

    // Interromper a base (força do contorno pesada pelo AOV) e o AOV, no pixel p
    float EdgeWeight(int2 p, float4 aov)
    {
        // Silhuetas: Sobel sobre ln(max(profundidade, 0,1))
        float f[9]; float3 n[9]; int k = 0;
        [unroll] for (int y = -1; y <= 1; y++) [unroll] for (int x = -1; x <= 1; x++)
        {
            int2 q = p + int2(x, y);
            f[k] = log(max(EyeDepth(q), 0.1)); n[k] = NormalAt(q); k++;
        }
        // filtro do Blender (1,2,1 / 0,0,0 / −1,−2,−1) e transposto; magnitude por canal
        float gx = (f[0] + 2 * f[1] + f[2]) - (f[6] + 2 * f[7] + f[8]);
        float gy = (f[0] + 2 * f[3] + f[6]) - (f[2] + 2 * f[5] + f[8]);
        float sil = saturate((sqrt(gx * gx + gy * gy) - _GW_Edge.x) * _GW_Edge.y);
        float3 nx = (n[0] + 2 * n[1] + n[2]) - (n[6] + 2 * n[7] + n[8]);
        float3 ny = (n[0] + 2 * n[3] + n[6]) - (n[2] + 2 * n[5] + n[8]);
        float quina = length(sqrt(nx * nx + ny * ny));
        quina = min(saturate((quina - _GW_Edge.z) * _GW_Edge.w), _GW_Edge2.x);
        float forca = saturate(max(sil, quina) * _GW_Edge2.y);
        float peso = aov.r * _GW_Edge2.z + (1.0 - aov.g);            // HP • Peso final
        return saturate(forca * peso) * _GW_Edge2.w;                 // HP • Traço seletivo × 1
    }

    // ---- A: luz de manhã + contorno sépia (alfa = interromper a base, usado em B)
    float4 FragA(Varyings i) : SV_Target
    {
        int2 p = int2(i.positionCS.xy);
        float3 c = LOAD_TEXTURE2D(_GW_Orig, p).rgb;
        float4 aov = LOAD_TEXTURE2D(_GW_Aov, p);
        bool garden = abs(aov.a - 0.5) < 0.05;
        if (garden)
        {
            // Desfocar só o exterior. O cartão e as barras da janela ficam fora do filtro.
            float3 total = c * 2;
            float weight = 2;
            [unroll] for (int j=0; j<12; ++j)
            {
                float angle = j * 2.399963;
                int2 offset = int2(round(float2(cos(angle),sin(angle)) * sqrt(j+1.0) * (1.65 * _GW_Size.y/1224.0)));
                int2 q = clamp(p+offset,int2(0,0),int2(_GW_Size.xy)-1);
                float w = abs(LOAD_TEXTURE2D(_GW_Aov,q).a - 0.5) < 0.05 ? 1 : 0;
                total += OrigAt(q) * w;
                weight += w;
            }
            c = lerp(total/weight,float3(0.83,0.91,0.88),0.12);
        }
        // Suavizar as transições de alto contraste, sem arrastar realces HDR.
        float3 around = (OrigAt(p+int2(1,0))+OrigAt(p-int2(1,0))
                       + OrigAt(p+int2(0,1))+OrigAt(p-int2(0,1))) * 0.25;
        if (!garden)
            c = lerp(c, min(around, c + 0.55), 0.33 * smoothstep(0.015,0.15,abs(Lum709(c-around))));
        c = lerp(c, c * _GW_Morning.rgb, aov.b);
        float ib = garden ? 0 : EdgeWeight(p, aov) * 0.82;
        c = lerp(c, c * _GW_Sepia.rgb, ib);
        return float4(c, ib);
    }

    // ---- Bloom (Glare Bloom do Blender, aproximado por cadeia de mips)
    float4 FragPrefilter(Varyings i) : SV_Target
    {
        float2 uv = i.texcoord; float2 t = _GW_BloomTexel.xy;
        float3 c = 0;
        c += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2(-0.5, -0.5), 0).rgb;
        c += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2( 0.5, -0.5), 0).rgb;
        c += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2(-0.5,  0.5), 0).rgb;
        c += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2( 0.5,  0.5), 0).rgb;
        c *= 0.25;
        float th = _GW_Bloom1.x, knee = max(th * _GW_Bloom1.y, 1e-5);
        float br = max(c.r, max(c.g, c.b));
        float soft = clamp(br - th + knee, 0.0, 2.0 * knee); soft = soft * soft / (4.0 * knee + 1e-5);
        float contrib = max(soft, br - th) / max(br, 1e-5);
        float3 h = c * contrib;
        h = min(h, _GW_Bloom1.z.xxx);                                 // Clamp · Maximum
        return float4(h, 1);
    }
    float4 FragDown(Varyings i) : SV_Target
    {
        float2 uv = i.texcoord; float2 t = _GW_BloomTexel.xy;
        float3 a = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2(-1, -1), 0).rgb;
        float3 b = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2( 1, -1), 0).rgb;
        float3 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2(-1,  1), 0).rgb;
        float3 d = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2( 1,  1), 0).rgb;
        float3 e = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb;
        return float4((a + b + c + d) * 0.125 + e * 0.5, 1);
    }
    float4 FragUp(Varyings i) : SV_Target
    {
        float2 uv = i.texcoord; float2 t = _GW_BloomTexel.xy;
        float3 s = 0;
        s += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2(-1, -1), 0).rgb * 1;
        s += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2( 0, -1), 0).rgb * 2;
        s += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2( 1, -1), 0).rgb * 1;
        s += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2(-1,  0), 0).rgb * 2;
        s += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb * 4;
        s += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2( 1,  0), 0).rgb * 2;
        s += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2(-1,  1), 0).rgb * 1;
        s += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2( 0,  1), 0).rgb * 2;
        s += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + t * float2( 1,  1), 0).rgb * 1;
        return float4(s / 16.0, 1);                                   // somado ao nível de cima (Blend One One)
    }

    // ---- B: bloom, tinta de noz, traço a nanquim, massas de sombra, névoa, exposição e AgX
    float3 AgX(float3 lin)
    {
        float3 l = log2(max(lin, 1e-10) / 0.18);
        float3 t = saturate((l - _GW_Tone.z) / (_GW_Tone.w - _GW_Tone.z));
        const float N = 64.0;
        float3 uvw = t * ((N - 1.0) / N) + 0.5 / N;
        float3 disp = SAMPLE_TEXTURE3D_LOD(_GW_Lut, sampler_GW_Lut, uvw, 0).rgb;   // valores de tela (sRGB) gravados pelo Blender
        return SRGBToLinear(disp);                                    // a saída da Unity codifica de volta para sRGB
    }

    float4 FragB(Varyings i) : SV_Target
    {
        int2 p = int2(i.positionCS.xy);
        float4 a = LOAD_TEXTURE2D_X(_BlitTexture, p);                  // resultado de A (alfa = ib)
        float3 c = a.rgb; float ib = a.a;
        float4 aov = LOAD_TEXTURE2D(_GW_Aov, p);
        // Bloom • vitrais (saída Image = entrada + brilho)
        if (_GW_Bloom2.y > 0.5)
        {
            float3 g = SAMPLE_TEXTURE2D_LOD(_GW_Bloom, sampler_LinearClamp, (p + 0.5) * _GW_Size.zw, 0).rgb / max(_GW_Bloom2.z, 1.0);
            float lg = Lum709(g); g = lerp(lg.xxx, g, _GW_Bloom2.x);  // saturação
            c += g * _GW_BloomTint.rgb * _GW_Bloom1.w;
        }
        // HP • Tinta de noz
        c = lerp(c, c * _GW_Walnut.rgb, aov.r * ib);
        // Traço a nanquim
        float traco = 0;
        if (_GW_InkOn.x > 0.5)
        {
            float s = _GW_Px;
            float d0 = max(EyeDepth(p), 0.1);
            float cam = 1.0 / (d0 + 1.0);
            float m1 = cam, m2 = cam, m3 = cam, m5 = cam;
            if (_GW_InkOn.y > 0.5)
            {
                // M08 · amostras fixas: grade de 11×11 em pixels do Blender, espaçada por s (custo constante com a resolução)
                [unroll] for (int y = -5; y <= 5; y++)
                [unroll] for (int x = -5; x <= 5; x++)
                {
                    float r2 = x * x + y * y;
                    if (r2 > 25.0) continue;
                    float cq = 1.0 / (max(EyeDepth(p + int2(round(float2(x, y) * s))), 0.1) + 1.0);
                    m5 = max(m5, cq);
                    if (r2 <= 9.0) m3 = max(m3, cq);
                    if (r2 <= 4.0) m2 = max(m2, cq);
                    if (r2 <= 1.0) m1 = max(m1, cq);
                }
            }
            else
            {
            int R = (int)ceil(5.0 * s);
            [loop] for (int y = -R; y <= R; y++)
            [loop] for (int x = -R; x <= R; x++)
            {
                float r2 = x * x + y * y;
                if (r2 > 25.0 * s * s) continue;
                float cq = 1.0 / (max(EyeDepth(p + int2(x, y)), 0.1) + 1.0);
                m5 = max(m5, cq);
                if (r2 <= 9.0 * s * s) m3 = max(m3, cq);
                if (r2 <= 4.0 * s * s) m2 = max(m2, cq);
                if (r2 <= 1.0 * s * s) m1 = max(m1, cq);
            }
            }
            float p1 = saturate((m1 / cam - 1.017) * 16.0) * MapR(m1, 0.106, 0.285, 0.0, 0.72);
            float p2 = saturate((m2 / cam - 1.029) * 12.0) * MapR(m2, 0.206, 0.38, 0.0, 0.885);
            float p3 = saturate((m3 / cam - 1.041) * 9.0) * MapR(m3, 0.296, 0.418, 0.0, 0.965);
            float inten = saturate(max(max(p2, p3), p1) * _GW_Ink.a);
            float corpo = MapR(m5 / cam, 1.064, 1.184, 0.0, 1.0) * MapR(m5, 0.324, 0.446, 0.0, 0.74);
            // luz sobre a linha: Blur gaussiano de 6 px da imagem original, convertido para valor (média RGB)
            float3 bl = 0; float wsum = 0;
            if (_GW_InkOn.y > 0.5)
            {
                // M08 · amostras fixas: 13×13 em pixels do Blender (sigma 2), espaçadas por s
                [unroll] for (int by = -6; by <= 6; by++)
                [unroll] for (int bx = -6; bx <= 6; bx++)
                {
                    float w = exp(-(bx * bx + by * by) / 8.0);
                    bl += OrigAt(p + int2(round(float2(bx, by) * s))) * w; wsum += w;
                }
            }
            else
            {
            int B = (int)ceil(6.0 * s); float sig = 2.0 * s;
            [loop] for (int by = -B; by <= B; by++)
            [loop] for (int bx = -B; bx <= B; bx++)
            {
                float w = exp(-(bx * bx + by * by) / (2.0 * sig * sig));
                bl += OrigAt(p + int2(bx, by)) * w; wsum += w;
            }
            }
            float luz = MapR(dot(bl / wsum, 1.0 / 3.0), 0.045, 0.79, 0.0, 0.114);
            float2 pix = float2(p.x, _GW_Size.y - 1 - p.y) / s;           // Pixel do Blender (origem embaixo)
            float ruido = gw_noise2(pix * 0.025, 0.63, 0.5, 2.0, 0.25);
            float largura = MapR(ruido - luz, 0.441, 0.562, 0.32, 0.61);
            traco = max(corpo * largura, inten);
            c = lerp(c, c * _GW_Ink.rgb, traco * (abs(aov.a - 0.5) < 0.05 ? 0.08 : 0.78));
        }
        // Massas de sombra
        if (_GW_Shadow.w > 0.5)
        {
            float faixa = saturate(Lum709(c) * _GW_Shadow.x + _GW_Shadow.y);
            float3 m = lerp(c, c * _GW_ShadowCol.rgb, faixa);
            float3 am = lerp(m, m + _GW_Plum.rgb, faixa);
            c = lerp(c, am, _GW_Shadow.z);
        }
        // Névoa (profundidade em metros)
        if (_GW_Fog.w > 0.5)
        {
            float fac = saturate((EyeDepth(p) - _GW_Fog.x) / _GW_Fog.y) * _GW_Fog.z;
            c = lerp(c, _GW_FogCol.rgb, fac);
        }
        // Rebatimento suave nas sombras profundas da oficina.
        c += float3(0.010,0.0065,0.008) * (1.0-smoothstep(0.0,0.10,Lum709(c)));
        // Exposição + AgX
        c *= exp2(_GW_Tone.x);
        if (_GW_Tone.y > 0.5) c = AgX(c);
        return float4(c, 1);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off

        Pass { Name "AovDepth" ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma vertex vD
            #pragma fragment fD
            float4 vD(float4 pos : POSITION) : SV_POSITION { return TransformObjectToHClip(pos.xyz); }
            half4 fD() : SV_Target { return 0; }
            ENDHLSL }
        Pass { Name "A"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragA
            ENDHLSL }
        Pass { Name "Prefilter"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragPrefilter
            ENDHLSL }
        Pass { Name "Down"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDown
            ENDHLSL }
        Pass { Name "Up" Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragUp
            ENDHLSL }
        Pass { Name "B"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragB
            ENDHLSL }
    }
}
