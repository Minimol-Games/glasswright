// H · a correção de cor e o brilho (HTML: gw102_aplica): a matriz sobre as cores lineares e o brilho sobre os bytes sRGB.
#ifndef GLASSWRIGHT_SCREEN_CORRECTION_INCLUDED
#define GLASSWRIGHT_SCREEN_CORRECTION_INCLUDED

float4 _GwCorrectionR;
float4 _GwCorrectionG;
float4 _GwCorrectionB;

float3 GwToSrgb(float3 c)
{
    return c <= 0.0031308 ? c * 12.92 : 1.055 * pow(max(c, 1e-6), 1 / 2.4) - 0.055;
}

float3 GwToLinear(float3 c)
{
    return c <= 0.04045 ? c / 12.92 : pow((c + 0.055) / 1.055, 2.4);
}

float3 GwCorrect(float3 rgb, float brightness)
{
    rgb = saturate(rgb);
    rgb = saturate(float3(dot(_GwCorrectionR.rgb, rgb), dot(_GwCorrectionG.rgb, rgb), dot(_GwCorrectionB.rgb, rgb)));
    return brightness == 1 ? rgb : GwToLinear(saturate(GwToSrgb(rgb) * brightness));
}
#endif
