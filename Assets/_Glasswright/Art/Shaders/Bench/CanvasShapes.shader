// D06 · formas do canvas por cima da mesa (TableSolderLayer): cada quad é uma forma do SolderArt, um arco, uma elipse ou
// um segmento, preenchido ou traçado (lineCap butt), com uma cor ou um gradiente radial de duas circunferências
// (createRadialGradient, até 3 paradas), o globalAlpha e a mistura. Pré-multiplicado com Blend One OneMinusSrcAlpha:
// a forma "lighter" sai com alfa 0 e soma. As cores chegam em bytes sRGB (0–1), como no HTML; a interpolação do
// gradiente é nesses bytes, e no fim a cor vira linear para o projeto (Linear Color Space).
//
// Vértice: uv0 = local (px da mesa, y para baixo, a partir do centro), flags (tipo + 4 traço + 8 lighter), parada do
// meio; uv1 = largura, rx, ry, rotação; uv2 = ângulo inicial, final, alfa, paradas (0 = cor); uv3 = fim do segmento
// e centro 0 do gradiente; uv4 = centro 1, r0, r1; uv5–uv7 = cores das paradas (uv5 é a cor sem gradiente).
Shader "Glasswright/Bench/CanvasShapes"
{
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

            struct Attributes
            {
                float3 position : POSITION;
                float4 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                float4 uv2 : TEXCOORD2;
                float4 uv3 : TEXCOORD3;
                float4 uv4 : TEXCOORD4;
                float4 uv5 : TEXCOORD5;
                float4 uv6 : TEXCOORD6;
                float4 uv7 : TEXCOORD7;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 uv0 : TEXCOORD0;
                nointerpolation float4 uv1 : TEXCOORD1;
                nointerpolation float4 uv2 : TEXCOORD2;
                nointerpolation float4 uv3 : TEXCOORD3;
                nointerpolation float4 uv4 : TEXCOORD4;
                nointerpolation float4 uv5 : TEXCOORD5;
                nointerpolation float4 uv6 : TEXCOORD6;
                nointerpolation float4 uv7 : TEXCOORD7;
            };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.position = TransformObjectToHClip(i.position);
                o.uv0 = i.uv0;
                o.uv1 = i.uv1;
                o.uv2 = i.uv2;
                o.uv3 = i.uv3;
                o.uv4 = i.uv4;
                o.uv5 = i.uv5;
                o.uv6 = i.uv6;
                o.uv7 = i.uv7;
                return o;
            }

            static const float TwoPi = 6.28318530718;

            // Cobertura do arco entre a0 e a1 (no sentido do canvas): 1 dentro do setor, com borda suave de aa px no
            // raio r. Volta inteira (a1 − a0 ≥ 2π) não recorta.
            float ArcCoverage(float2 p, float a0, float a1, float r, float aa)
            {
                float span = a1 - a0;
                if (span >= TwoPi) return 1;
                float t = atan2(p.y, p.x) - a0;
                t -= floor(t / TwoPi) * TwoPi;
                if (t > span + (TwoPi - span) / 2) t -= TwoPi;
                return saturate(min(t, span - t) * max(r, 1) / aa + .5);
            }

            // O gradiente radial do canvas entre as circunferências (c0, r0) e (c1, r1): o maior ω com r(ω) ≥ 0 cuja
            // circunferência passa pelo ponto; fora de todas, transparente.
            float GradientOmega(float2 p, float2 c0, float r0, float2 c1, float r1, out bool ok)
            {
                float2 cd = c1 - c0;
                float dr = r1 - r0;
                float2 pd = p - c0;
                float a = dot(cd, cd) - dr * dr;
                float b = dot(pd, cd) + r0 * dr;
                float c = dot(pd, pd) - r0 * r0;
                ok = true;
                if (abs(a) < 1e-4)
                {
                    if (abs(b) < 1e-6) { ok = false; return 0; }
                    float w = c / (2 * b);
                    ok = r0 + w * dr >= 0;
                    return w;
                }
                float disc = b * b - a * c;
                if (disc < 0) { ok = false; return 0; }
                float s = sqrt(disc);
                float w1 = (b + s) / a, w2 = (b - s) / a;
                float hi = max(w1, w2), lo = min(w1, w2);
                if (r0 + hi * dr >= 0) return hi;
                ok = r0 + lo * dr >= 0;
                return lo;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv0.xy;
                int flags = (int)round(i.uv0.z);
                int kind = flags & 3;
                bool stroke = (flags & 4) != 0;
                bool lighter = (flags & 8) != 0;
                float width = i.uv1.x;
                float2 radii = i.uv1.yz;
                float aa = max(fwidth(p.x), fwidth(p.y));

                float cov;
                if (kind == 2)
                {
                    // Segmento de 0 a uv3.xy, ponta reta.
                    float2 e = i.uv3.xy;
                    float len = max(length(e), 1e-5);
                    float2 dir = e / len;
                    float u = dot(p, dir);
                    float v = abs(dot(p, float2(-dir.y, dir.x)));
                    float sd = max(max(-u, u - len), v - width / 2);
                    cov = saturate(.5 - sd / aa);
                }
                else
                {
                    float2 q = p;
                    float r = radii.x;
                    float sd;
                    if (kind == 1)
                    {
                        // Elipse girada: a distância aproximada pelo raio menor.
                        float cs = cos(i.uv1.w), sn = sin(i.uv1.w);
                        q = float2(cs * p.x + sn * p.y, -sn * p.x + cs * p.y);
                        float k = length(q / max(radii, 1e-4));
                        sd = (k - 1) * min(radii.x, radii.y);
                        r = min(radii.x, radii.y);
                    }
                    else sd = length(p) - r;
                    cov = stroke ? saturate(.5 - (abs(sd) - width / 2) / aa) : saturate(.5 - sd / aa);
                    cov *= ArcCoverage(q, i.uv2.x, i.uv2.y, r, aa);
                }

                float4 col;
                int stops = (int)round(i.uv2.w);
                if (stops == 0) col = i.uv5;
                else
                {
                    bool ok;
                    float w = GradientOmega(p, i.uv3.zw, i.uv4.z, i.uv4.xy, i.uv4.w, ok);
                    if (!ok) return 0;
                    w = saturate(w);
                    if (stops == 3)
                    {
                        float m = i.uv0.w;
                        col = w <= m ? lerp(i.uv5, i.uv6, w / max(m, 1e-5))
                                     : lerp(i.uv6, i.uv7, (w - m) / max(1 - m, 1e-5));
                    }
                    else col = lerp(i.uv5, i.uv6, w);
                }

                float a = col.a * i.uv2.z * cov;
                float3 rgb = col.rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                rgb = SRGBToLinear(rgb);
                #endif
                return float4(rgb * a, lighter ? 0 : a);
            }
            ENDHLSL
        }
    }
}
