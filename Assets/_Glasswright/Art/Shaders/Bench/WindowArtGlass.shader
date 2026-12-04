// D13 · o vidro de uma região do desenho (HTML: bancada Ei), por tipo: catedral (e dupla face), opalescente,
// martelado, pintado e joia. Três passes, desenhados com a malha da região:
//   Base      gradiente/cor, padrões e brilhos do tipo; liga o bit 64 (região atual) do stencil
//   JewelLight ponto de brilho e contra-brilho da joia, depois da borda (que é um traço, desenhado entre os dois)
//   SoftLight luz suave (yi) sobre a cópia da arte já pintada (_ArtCopy), como o soft-light do canvas
// Uniformes por região (MaterialPropertyBlock), em px da arte: _Bounds = bbox (x, y, w, h); _K = escala da arte;
// _Lit = mesa de luz acesa (1) ou apagada (0); cores já calculadas pelo GlassColors (bytes / 255).
Shader "Glasswright/Bench/WindowArtGlass"
{
    Properties
    {
        [NoScaleOffset] _Clouds ("Opalescent clouds (bi)", 2D) = "black" {}
        [NoScaleOffset] _Streaks ("Opalescent streaks (zi)", 2D) = "black" {}
        [NoScaleOffset] _Hammered ("Hammered (xi)", 2D) = "black" {}
        [NoScaleOffset] _Hatch ("Painted hatch (vi)", 2D) = "black" {}
        [NoScaleOffset] _Cathedral ("Cathedral (Ai)", 2D) = "black" {}
        [NoScaleOffset] _SoftLight ("Soft light noise (yi)", 2D) = "gray" {}
        _GlassType ("Glass type (0 cathedral, 1 opalescent, 2 hammered, 3 painted, 4 jewel)", Float) = 0
        _Lit ("Lit", Float) = 1
        _K ("Art scale", Float) = 1
        _Bounds ("Bounds px (x, y, w, h)", Vector) = (0, 0, 1, 1)
        _ColorA ("Color A", Vector) = (0, 0, 0, 1)
        _ColorB ("Color B", Vector) = (0, 0, 0, 1)
        _ColorC ("Color C", Vector) = (0, 0, 0, 1)
        _ColorD ("Color D", Vector) = (0, 0, 0, 1)
        _Offsets ("Pattern offsets (layer 0 xy, layer 1 zw)", Vector) = (0, 0, 0, 0)
        _SoftOffset ("Soft light offset (xy)", Vector) = (0, 0, 0, 0)
    }

    HLSLINCLUDE
    #include "WindowArtCommon.hlsl"

    TEXTURE2D(_Clouds); SAMPLER(sampler_Clouds);
    TEXTURE2D(_Streaks); SAMPLER(sampler_Streaks);
    TEXTURE2D(_Hammered); SAMPLER(sampler_Hammered);
    TEXTURE2D(_Hatch); SAMPLER(sampler_Hatch);
    TEXTURE2D(_Cathedral); SAMPLER(sampler_Cathedral);
    TEXTURE2D(_SoftLight); SAMPLER(sampler_SoftLight);
    TEXTURE2D(_ArtCopy);

    CBUFFER_START(UnityPerMaterial)
    float4 _Clouds_TexelSize, _Streaks_TexelSize, _Hammered_TexelSize, _Hatch_TexelSize, _Cathedral_TexelSize;
    float4 _SoftLight_TexelSize;
    float _GlassType, _Lit, _K;
    float4 _Bounds, _ColorA, _ColorB, _ColorC, _ColorD, _Offsets, _SoftOffset;
    CBUFFER_END

    #define PATTERN(name, p, offset, scale) \
        SamplePattern(name, sampler##name, name##_TexelSize, p, offset, scale)

    float3 VerticalGradient(float2 p)
    {
        return lerp(_ColorA.rgb, _ColorB.rgb, saturate((p.y - _Bounds.y) / max(_Bounds.w, 1e-6)));
    }

    float4 BaseFrag(Varyings i) : SV_Target
    {
        float2 p = i.canvasPos;
        float x = _Bounds.x, y = _Bounds.y, w = _Bounds.z, h = _Bounds.w;
        bool lit = _Lit > 0.5;
        float3 c;
        int type = (int)round(_GlassType);
        if (type == 1) // opalescente
        {
            c = VerticalGradient(p);
            float4 clouds = PATTERN(_Clouds, p, _Offsets.xy, max(0.5, _K * 0.9));
            c = Over(c, float4(clouds.rgb, clouds.a * (lit ? 0.42 : 0.62)));
            float4 streaks = PATTERN(_Streaks, p, _Offsets.zw, max(0.4, _K * 0.7));
            c = Over(c, float4(streaks.rgb, streaks.a * (lit ? 0.5 : 0.35)));
            if (lit)
            {
                float t = saturate(length(p - float2(x + w / 2, y + h / 2)) / max(max(w, h) * 0.6, 1e-6));
                c = Over(c, float4(1, 250.0 / 255, 235.0 / 255, 0.30 * (1 - t)));
            }
            else
                c = Over(c, _ColorC); // véu leitoso: V3(cor, #E4DCD0, .6) a .55
        }
        else if (type == 2) // martelado
        {
            c = VerticalGradient(p);
            c = Over(c, PATTERN(_Hammered, p, _Offsets.xy, clamp(_K * 1.05, 0.6, 1.5)));
        }
        else if (type == 3) // pintado: a hachura não tem transformação
        {
            c = _ColorA.rgb;
            c = Over(c, PATTERN(_Hatch, p, float2(0, 0), 1));
        }
        else if (type == 4) // joia: radial em (.38w, .34h) e 8 facetas a partir do centro
        {
            float2 center = float2(x + w * 0.38, y + h * 0.34);
            float t = length(p - center) / max(max(w, h) * 0.78, 1e-6);
            c = GradientAt(t, float4(0, 0.4, 1, 1), _ColorA, _ColorB, _ColorC, _ColorC, 3).rgb;
            float2 d = p - float2(x + w / 2, y + h / 2);
            float a = atan2(d.y, d.x) - 0.2;
            a = a - TWO_PI * floor(a / TWO_PI);
            int q = (int)floor(a / (TWO_PI / 8));
            c = Over(c, (q & 1) ? float4(1, 1, 1, 0.10) : float4(0, 0, 0, 0.10));
        }
        else // catedral (default)
        {
            c = VerticalGradient(p);
            c = Over(c, PATTERN(_Cathedral, p, _Offsets.xy, clamp(_K * 0.9, 0.45, 1.4)));
        }
        return float4(c, 1);
    }

    float4 JewelLightFrag(Varyings i) : SV_Target
    {
        float2 p = i.canvasPos;
        float x = _Bounds.x, y = _Bounds.y, w = _Bounds.z, h = _Bounds.w;
        float r = max(1.2, min(w, h) * 0.15);
        float a1 = 0.95 * (1 - saturate(length(p - float2(x + w * 0.33, y + h * 0.28)) / r));
        float3 s1 = float3(1, 1, 1);
        float4 s2 = float4(0, 0, 0, 0);
        if (_Lit > 0.5)
        {
            float t = saturate(length(p - float2(x + w * 0.66, y + h * 0.72)) / (r * 1.6));
            s2 = lerp(_ColorD, float4(_ColorB.rgb, 0), t); // D1(cor, .7) a .7 → cor a 0
        }
        // As duas camadas, uma sobre a outra, como uma só fonte para a mistura source-over.
        float a = 1 - (1 - a1) * (1 - s2.a);
        float3 col = (s1 * a1 * (1 - s2.a) + s2.rgb * s2.a) / max(a, 1e-6);
        return float4(col, a);
    }

    // Soft-light do canvas (W3C Compositing): B(Cb, Cs).
    float3 SoftLightBlend(float3 cb, float3 cs)
    {
        float3 d = cb <= 0.25 ? ((16 * cb - 12) * cb + 4) * cb : sqrt(cb);
        return cs <= 0.5 ? cb - (1 - 2 * cs) * cb * (1 - cb) : cb + (2 * cs - 1) * (d - cb);
    }

    float4 SoftLightFrag(Varyings i) : SV_Target
    {
        float3 cb = LOAD_TEXTURE2D(_ArtCopy, int2(i.positionCS.xy)).rgb;
        float3 cs = PATTERN(_SoftLight, i.canvasPos, _SoftOffset.xy, max(0.5, _K * 1.2)).rgb;
        float a = _Lit > 0.5 ? 0.55 : 0.4;
        return float4(lerp(cb, SoftLightBlend(cb, cs), a), 1);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Cull Off ZWrite Off ZTest Always

        Pass // 0
        {
            Name "Base"
            Blend One Zero
            Stencil { Ref 128 ReadMask 128 WriteMask 64 Comp Equal Pass Invert }
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment BaseFrag
            ENDHLSL
        }
        Pass // 1
        {
            Name "JewelLight"
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            Stencil { Ref 192 ReadMask 192 Comp Equal Pass Keep }
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment JewelLightFrag
            ENDHLSL
        }
        Pass // 2
        {
            Name "SoftLight"
            Blend One Zero
            Stencil { Ref 128 ReadMask 128 Comp Equal Pass Keep }
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment SoftLightFrag
            ENDHLSL
        }
    }
}
