// D13 · pinturas simples da arte do vitral (HTML: bancada Le): fundo da silhueta, traços (chumbo, moldura, grisalha,
// chanfro das regiões), faixa de reflexo e véu do vitral apagado. A cor é sólida, gradiente linear ou radial
// (_Mode 0, 1, 2). O recorte (clip do canvas) e o "traço pinta cada pixel uma vez" ficam no stencil:
//   bit 128 = dentro da silhueta; bit 64 = dentro da região atual; bit 32 = já pintado por este traço.
Shader "Glasswright/Bench/WindowArtPaint"
{
    Properties
    {
        _Mode ("Mode (0 solid, 1 linear, 2 radial)", Float) = 0
        _ColorA ("Color 0", Vector) = (0, 0, 0, 1)
        _ColorB ("Color 1", Vector) = (0, 0, 0, 1)
        _ColorC ("Color 2", Vector) = (0, 0, 0, 1)
        _ColorD ("Color 3", Vector) = (0, 0, 0, 1)
        _Stops ("Stops", Vector) = (0, 1, 1, 1)
        _StopCount ("Stop count", Float) = 1
        _P0 ("Start point / center", Vector) = (0, 0, 0, 0)
        _P1 ("End point / (radius, 0)", Vector) = (1, 0, 0, 0)
        _Premultiply ("Premultiply output (screen)", Float) = 0
    }

    HLSLINCLUDE
    #include "WindowArtCommon.hlsl"

    CBUFFER_START(UnityPerMaterial)
    float _Mode;
    float4 _ColorA, _ColorB, _ColorC, _ColorD, _Stops, _P0, _P1;
    float _StopCount, _Premultiply;
    CBUFFER_END

    float4 PaintFrag(Varyings i) : SV_Target
    {
        float4 c = _ColorA;
        if (_Mode > 0.5)
        {
            float t = _Mode > 1.5 ? length(i.canvasPos - _P0.xy) / max(_P1.x, 1e-6) : LinearT(i.canvasPos, _P0.xy, _P1.xy);
            c = GradientAt(t, _Stops, _ColorA, _ColorB, _ColorC, _ColorD, (int)_StopCount);
        }
        if (_Premultiply > 0.5) c.rgb *= c.a;
        return c;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest Always

        Pass // 0: fundo da silhueta (O6), liga o bit 128
        {
            Name "SilhouetteFill"
            Blend One Zero
            Stencil { Ref 128 WriteMask 128 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment PaintFrag
            ENDHLSL
        }
        Pass // 1: traço dentro da silhueta, cada pixel uma vez (liga o bit 32)
        {
            Name "SilhouetteOnce"
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            Stencil { Ref 128 ReadMask 160 WriteMask 32 Comp Equal Pass Invert }
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment PaintFrag
            ENDHLSL
        }
        Pass // 2: desliga o bit 32 onde o traço passou
        {
            Name "ClearOnce"
            ColorMask 0
            Stencil { Ref 0 WriteMask 32 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment PaintFrag
            ENDHLSL
        }
        Pass // 3: marca a região atual (bit 64), dentro da silhueta
        {
            Name "SetRegion"
            ColorMask 0
            Stencil { Ref 128 ReadMask 128 WriteMask 64 Comp Equal Pass Invert }
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment PaintFrag
            ENDHLSL
        }
        Pass // 4: traço recortado pela região atual, cada pixel uma vez
        {
            Name "RegionOnce"
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            Stencil { Ref 192 ReadMask 224 WriteMask 32 Comp Equal Pass Invert }
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment PaintFrag
            ENDHLSL
        }
        Pass // 5: desliga os bits da região e do traço
        {
            Name "ClearRegion"
            ColorMask 0
            Stencil { Ref 0 WriteMask 96 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment PaintFrag
            ENDHLSL
        }
        Pass // 6: preenchimento dentro da silhueta (faixa de reflexo)
        {
            Name "SilhouetteOver"
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            Stencil { Ref 128 ReadMask 128 Comp Equal Pass Keep }
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment PaintFrag
            ENDHLSL
        }
        Pass // 7: multiply dentro da silhueta (vitral apagado), alfa mantido
        {
            Name "SilhouetteMultiply"
            Blend DstColor Zero, Zero One
            Stencil { Ref 128 ReadMask 128 Comp Equal Pass Keep }
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment PaintFrag
            ENDHLSL
        }
        Pass // 8: screen dentro da silhueta (cor pré-multiplicada pelo alfa), alfa mantido
        {
            Name "SilhouetteScreen"
            Blend OneMinusDstColor One, Zero One
            Stencil { Ref 128 ReadMask 128 Comp Equal Pass Keep }
            HLSLPROGRAM
            #pragma vertex WindowArtVert
            #pragma fragment PaintFrag
            ENDHLSL
        }
    }
}
