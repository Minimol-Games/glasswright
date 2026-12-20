// Antisserrilhado de estudo (FXAA simplificado) no fim do compositor: suaviza o contorno sépia de 1 px e o recorte
// alfa do Pell sem ligar o pós-processamento do URP (que mudaria a cor sobre o Guache). Decisão do Mauricio, 18/12/2026.
Shader "Hidden/Glasswright/LookDev/GW_FXAA"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "FXAA"
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment F
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float4 _GwAaParams; // x = limiar de borda, y = limiar mínimo, z = subpixel
            float3 S(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb; }
            float L(float3 c) { return sqrt(max(dot(c, float3(0.299, 0.587, 0.114)), 0)); }
            half4 F(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord, px = _BlitTexture_TexelSize.xy;
                float3 cM = S(uv);
                float lM = L(cM), lN = L(S(uv + float2(0, px.y))), lS = L(S(uv - float2(0, px.y)));
                float lE = L(S(uv + float2(px.x, 0))), lW = L(S(uv - float2(px.x, 0)));
                float lo = min(lM, min(min(lN, lS), min(lE, lW))), hi = max(lM, max(max(lN, lS), max(lE, lW)));
                float range = hi - lo;
                if (range < max(_GwAaParams.y, hi * _GwAaParams.x)) return half4(cM, 1);
                float lNE = L(S(uv + px)), lNW = L(S(uv + float2(-px.x, px.y))), lSE = L(S(uv + float2(px.x, -px.y))), lSW = L(S(uv - px));
                float edgeH = abs(lNW + lNE - 2 * lN) + 2 * abs(lW + lE - 2 * lM) + abs(lSW + lSE - 2 * lS);
                float edgeV = abs(lNW + lSW - 2 * lW) + 2 * abs(lN + lS - 2 * lM) + abs(lNE + lSE - 2 * lE);
                bool horz = edgeH >= edgeV;
                float l1 = horz ? lS : lW, l2 = horz ? lN : lE;
                float g1 = abs(l1 - lM), g2 = abs(l2 - lM);
                float step = horz ? px.y : px.x; if (g1 >= g2) step = -step;
                float2 e = uv + (horz ? float2(0, step * 0.5) : float2(step * 0.5, 0));
                float2 dir = horz ? float2(px.x, 0) : float2(0, px.y);
                float lEdge = 0.5 * (lM + (g1 >= g2 ? l1 : l2)), grad = 0.25 * max(g1, g2);
                float2 p1 = e - dir, p2 = e + dir; float d1 = L(S(p1)) - lEdge, d2 = L(S(p2)) - lEdge;
                [unroll] for (int k = 0; k < 8; k++)
                {
                    if (abs(d1) < grad) { p1 -= dir * (k < 3 ? 1 : 2); d1 = L(S(p1)) - lEdge; }
                    if (abs(d2) < grad) { p2 += dir * (k < 3 ? 1 : 2); d2 = L(S(p2)) - lEdge; }
                }
                float dist1 = horz ? uv.x - p1.x : uv.y - p1.y, dist2 = horz ? p2.x - uv.x : p2.y - uv.y;
                bool near1 = dist1 < dist2; float dmin = min(dist1, dist2);
                bool ok = ((near1 ? d1 : d2) < 0) != ((lM - lEdge) < 0);
                float off = ok ? 0.5 - dmin / (dist1 + dist2) : 0;
                float avg = (2 * (lN + lS + lE + lW) + lNE + lNW + lSE + lSW) / 12;
                float sub = saturate(abs(avg - lM) / range); sub = smoothstep(0, 1, sub); sub = sub * sub * _GwAaParams.z;
                off = max(off, sub);
                float2 fuv = uv + (horz ? float2(0, off * step) : float2(off * step, 0));
                return half4(S(fuv), 1);
            }
            ENDHLSL
        }
    }
}
