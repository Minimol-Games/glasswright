// C16 · a arte do vitral como sai na foto da parede: sem cor, sépia e com menos contraste. HTML: memPhoto,
// filter "grayscale(1) sepia(0.55) brightness(1.15) contrast(0.8)", aplicado nos bytes sRGB.
// C12 · com _Grey em 0, o selo do cliente no mapa: "sepia(0.85) contrast(0.95)" (NV.selo). Usado só pelo Graphics.Blit.
Shader "Glasswright/House/SepiaPhoto"
{
    Properties
    {
        _MainTex ("Window art", 2D) = "black" {}
        _Grey ("Grayscale", Range(0, 1)) = 1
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
            float _Grey;
            float _Sepia;
            float _Brightness;
            float _Contrast;

            float4 Frag(v2f_img i) : SV_Target
            {
                // A arte guarda os bytes sRGB numa textura linear, como no WindowArtDisplay.
                float4 c = tex2D(_MainTex, i.uv);
                float grey = dot(c.rgb, float3(0.2126, 0.7152, 0.0722));
                float3 rgb = lerp(c.rgb, grey, _Grey);
                // A matriz sépia do CSS.
                float3 sepia = float3(dot(rgb, float3(0.393, 0.769, 0.189)), dot(rgb, float3(0.349, 0.686, 0.168)),
                    dot(rgb, float3(0.272, 0.534, 0.131)));
                rgb = saturate(lerp(rgb, sepia, _Sepia));
                rgb = saturate(rgb * _Brightness);
                rgb = saturate((rgb - 0.5) * _Contrast + 0.5);
                return float4(GammaToLinearSpace(rgb), c.a);
            }
            ENDHLSL
        }
    }
}
