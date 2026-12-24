// C16 · a arte do vitral como sai na foto da parede: sem cor, sépia e com menos contraste. HTML: memPhoto,
// filter "grayscale(1) sepia(0.55) brightness(1.15) contrast(0.8)", aplicado nos bytes sRGB. Usado só pelo Graphics.Blit.
Shader "Glasswright/House/SepiaPhoto"
{
    Properties
    {
        _MainTex ("Window art", 2D) = "black" {}
        _Sepia ("Sepia", Range(0, 1)) = 0.55
        _Brightness ("Brightness", Float) = 1.15
        _Contrast ("Contrast", Float) = 0.8
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Sepia;
            float _Brightness;
            float _Contrast;

            float4 Frag(v2f_img i) : SV_Target
            {
                // A arte guarda os bytes sRGB numa textura linear, como no WindowArtDisplay.
                float4 c = tex2D(_MainTex, i.uv);
                float grey = dot(c.rgb, float3(0.2126, 0.7152, 0.0722));
                // As somas das linhas da matriz sépia do CSS: sobre um cinza, cada canal é o cinza vezes a soma.
                float3 rgb = saturate(grey * lerp(float3(1, 1, 1), float3(1.351, 1.203, 0.937), _Sepia));
                rgb = saturate(rgb * _Brightness);
                rgb = saturate((rgb - 0.5) * _Contrast + 0.5);
                return float4(GammaToLinearSpace(rgb), c.a);
            }
            ENDHLSL
        }
    }
}
