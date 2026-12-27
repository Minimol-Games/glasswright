// H · a mesma correção sobre um painel do UI Toolkit (filtro do PanelCorrection.asset). A cor vem multiplicada pela
// transparência.
Shader "Glasswright/Screen/PanelCorrection"
{
    Properties
    {
        _MainTex ("Panel", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            #include "UnityUIEFilter.cginc"
            #include "ScreenCorrection.hlsl"

            sampler2D _MainTex;
            float _GwPanelBrightness;

            struct Interpolators
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Interpolators Vert(FilterVertexInput v)
            {
                Interpolators o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 Frag(Interpolators i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv);
                if (c.a <= 0) return 0;
                return float4(GwCorrect(c.rgb / c.a, _GwPanelBrightness) * c.a, c.a);
            }
            ENDHLSL
        }
    }
}
