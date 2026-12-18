// M06.6 · realce branco dos clicáveis (estudo). Passe 0: máscara do alvo com teste de profundidade contra a cena
// (respeita oclusão). Passe 1: contorno = máscara dilatada − máscara, mais banho opcional; composto sobre a cor final
// do compositor (depois do bloom, antes do HUD). Não altera os materiais dos objetos.
Shader "Hidden/Glasswright/LookDev/GW_RealceBranco"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        ENDHLSL

        Pass
        {
            Name "Mascara"
            ZTest LEqual ZWrite Off Cull Off
            Offset -1, -1
            BlendOp Max
            Blend One One
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            float _GwHlFade;
            float4 V(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 F() : SV_Target { return half4(_GwHlFade, 0, 0, 0); }
            ENDHLSL
        }

        Pass
        {
            Name "Composicao"
            ZTest Always ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment F
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float4 _GwHlParams; // x = espessura em px, y = opacidade do contorno, z = banho, w = 0
            half4 F(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord;
                float2 px = _BlitTexture_TexelSize.xy;
                float m = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).r;
                float r = max(_GwHlParams.x, 0.5);
                float mx = m;
                [unroll] for (int k = 0; k < 16; k++)
                {
                    float a = k * (6.2831853 / 16.0);
                    float2 d = float2(cos(a), sin(a)) * px;
                    mx = max(mx, SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + d * r).r);
                    mx = max(mx, SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + d * r * 0.5).r);
                }
                float edge = saturate(mx - m);
                float alpha = saturate(edge * _GwHlParams.y + m * _GwHlParams.z);
                return half4(1, 1, 1, alpha);
            }
            ENDHLSL
        }
    }
}
