// D13 · arte do vitral: o que os shaders de pintura e de vidro compartilham.
// Coordenadas: os vértices vêm em px da arte, como o canvas do HTML (x para a direita, y para baixo); o fragmento
// recebe a mesma posição interpolada (canvasPos). As cores são bytes do HTML / 255, sem conversão de gama: a arte
// é desenhada numa RenderTexture linear (UNorm) e misturada como o canvas mistura, nos valores sRGB crus.
#ifndef GLASSWRIGHT_WINDOW_ART_COMMON
#define GLASSWRIGHT_WINDOW_ART_COMMON

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

struct Attributes
{
    float3 positionOS : POSITION;
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 canvasPos : TEXCOORD0;
};

Varyings WindowArtVert(Attributes input)
{
    Varyings o;
    float3 world = TransformObjectToWorld(input.positionOS);
    o.positionCS = TransformWorldToHClip(world);
    o.canvasPos = world.xy;
    return o;
}

// Fonte sobre destino (source-over) com alfa não pré-multiplicado, destino opaco.
float3 Over(float3 dst, float4 src)
{
    return lerp(dst, src.rgb, src.a);
}

// Gradiente com até 4 paradas, cores interpoladas sem pré-multiplicar.
float4 GradientAt(float t, float4 stops, float4 c0, float4 c1, float4 c2, float4 c3, int count)
{
    t = saturate(t);
    if (count <= 1 || t <= stops.x) return c0;
    if (t <= stops.y || count == 2) return lerp(c0, c1, saturate((t - stops.x) / max(stops.y - stops.x, 1e-6)));
    if (t <= stops.z || count == 3) return lerp(c1, c2, saturate((t - stops.y) / max(stops.z - stops.y, 1e-6)));
    return lerp(c2, c3, saturate((t - stops.z) / max(stops.w - stops.z, 1e-6)));
}

// Gradiente linear do canvas: t é a projeção do ponto em p0→p1.
float LinearT(float2 p, float2 p0, float2 p1)
{
    float2 d = p1 - p0;
    return dot(p - p0, d) / max(dot(d, d), 1e-6);
}

// Amostra uma textura de padrão repetida com a transformação do canvas: translate(offset).scale(scale).
// A textura vem do PNG (linha 0 em cima); a Unity guarda a linha 0 embaixo, daí o 1 − v.
float4 SamplePattern(Texture2D tex, SamplerState samp, float4 texelSize, float2 p, float2 offset, float scale)
{
    float2 u = (p - offset) / scale;
    float2 uv = float2(u.x * texelSize.x, 1 - u.y * texelSize.y);
    return SAMPLE_TEXTURE2D(tex, samp, uv);
}

#endif
