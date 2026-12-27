// H · a correção de cor e o brilho sobre a imagem da câmera, depois do pós-processamento (ScreenCorrectionFeature).
Shader "Glasswright/Screen/Correction"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Name "ScreenCorrection"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "ScreenCorrection.hlsl"

            float _GwImageBrightness;

            float4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, i.texcoord);
                return float4(GwCorrect(c.rgb, _GwImageBrightness), c.a);
            }
            ENDHLSL
        }
    }
}
