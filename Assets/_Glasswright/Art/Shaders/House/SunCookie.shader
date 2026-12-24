// C05, C10 · o cookie do sol que entra pela janela: a arte do vitral projetada na direção da luz, em cor linear, e
// preto fora do vão (HTML: na.redraw, a homografia do canvas 1024 × 1024). Usado só pelo Graphics.Blit.
Shader "Glasswright/House/SunCookie"
{
    Properties
    {
        _MainTex ("Window art", 2D) = "black" {}
        _ToWindow ("Light plane to window plane (2 x 2)", Vector) = (1, 0, 0, 1)
        _Sizes ("Cookie side, window width, window height", Vector) = (1, 1, 1, 0)
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _ToWindow;
            float4 _Sizes;

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(appdata_img v)
            {
                Varyings o;
                o.positionCS = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * _Sizes.x;
                float2 uv = float2(dot(_ToWindow.xy, p), dot(_ToWindow.zw, p)) / _Sizes.yz + 0.5;
                float4 c = tex2Dlod(_MainTex, float4(uv, 0, 0));
                float inside = all(uv > 0) && all(uv < 1) ? c.a : 0;
                // A arte guarda os bytes sRGB numa textura linear, como no WindowArtDisplay.
                return float4(GammaToLinearSpace(c.rgb) * inside, 1);
            }
            ENDHLSL
        }
    }
}
