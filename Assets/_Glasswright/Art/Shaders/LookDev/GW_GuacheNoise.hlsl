// GlassWright · LookDev (M03) · porte do ruído e de nós de cor do Blender (EEVEE, GLSL) para HLSL.
// Fonte de referência: gpu_shader_common_hash.glsl, gpu_shader_material_noise.glsl, gpu_shader_material_fractal_noise.glsl,
// gpu_shader_common_color_utils.glsl (Blender 4.x/5.x). Mesma semente e mesmo hash => o padrão coincide com o do Blender.
#ifndef GW_GUACHE_NOISE_INCLUDED
#define GW_GUACHE_NOISE_INCLUDED

#define GW_ROT(x, k) (((x) << (k)) | ((x) >> (32u - (k))))
#define GW_FINAL(a, b, c) { c ^= b; c -= GW_ROT(b, 14u); a ^= c; a -= GW_ROT(c, 11u); b ^= a; b -= GW_ROT(a, 25u); \
    c ^= b; c -= GW_ROT(b, 16u); a ^= c; a -= GW_ROT(c, 4u); b ^= a; b -= GW_ROT(a, 14u); c ^= b; c -= GW_ROT(b, 24u); }

uint gw_hash_uint2(uint kx, uint ky)
{
    uint a, b, c; a = b = c = 0xdeadbeefu + (2u << 2u) + 13u;
    b += ky; a += kx; GW_FINAL(a, b, c); return c;
}
uint gw_hash_uint3(uint kx, uint ky, uint kz)
{
    uint a, b, c; a = b = c = 0xdeadbeefu + (3u << 2u) + 13u;
    c += kz; b += ky; a += kx; GW_FINAL(a, b, c); return c;
}
float gw_hash_vec2_to_float(float2 k) { return float(gw_hash_uint2(asuint(k.x), asuint(k.y))) / float(0xFFFFFFFFu); }
float3 gw_random_vec3_offset(float seed)
{
    return float3(100.0 + gw_hash_vec2_to_float(float2(seed, 0.0)) * 100.0,
                  100.0 + gw_hash_vec2_to_float(float2(seed, 1.0)) * 100.0,
                  100.0 + gw_hash_vec2_to_float(float2(seed, 2.0)) * 100.0);
}
float gw_fade(float t) { return t * t * t * (t * (t * 6.0 - 15.0) + 10.0); }
float gw_negate_if(float v, uint c) { return (c != 0u) ? -v : v; }
float gw_grad(uint hash, float x, float y, float z)
{
    uint h = hash & 15u;
    float u = h < 8u ? x : y;
    float vt = ((h == 12u) || (h == 14u)) ? x : z;
    float v = h < 4u ? y : vt;
    return gw_negate_if(u, h & 1u) + gw_negate_if(v, h & 2u);
}
float gw_perlin(float3 p)
{
    float3 fl = floor(p); int3 I = int3(fl); float3 f = p - fl;
    float u = gw_fade(f.x), v = gw_fade(f.y), w = gw_fade(f.z);
    uint X = uint(I.x), Y = uint(I.y), Z = uint(I.z);
    float v0 = gw_grad(gw_hash_uint3(X,      Y,      Z     ), f.x,       f.y,       f.z);
    float v1 = gw_grad(gw_hash_uint3(X + 1u, Y,      Z     ), f.x - 1.0, f.y,       f.z);
    float v2 = gw_grad(gw_hash_uint3(X,      Y + 1u, Z     ), f.x,       f.y - 1.0, f.z);
    float v3 = gw_grad(gw_hash_uint3(X + 1u, Y + 1u, Z     ), f.x - 1.0, f.y - 1.0, f.z);
    float v4 = gw_grad(gw_hash_uint3(X,      Y,      Z + 1u), f.x,       f.y,       f.z - 1.0);
    float v5 = gw_grad(gw_hash_uint3(X + 1u, Y,      Z + 1u), f.x - 1.0, f.y,       f.z - 1.0);
    float v6 = gw_grad(gw_hash_uint3(X,      Y + 1u, Z + 1u), f.x,       f.y - 1.0, f.z - 1.0);
    float v7 = gw_grad(gw_hash_uint3(X + 1u, Y + 1u, Z + 1u), f.x - 1.0, f.y - 1.0, f.z - 1.0);
    float x1 = 1.0 - u, y1 = 1.0 - v, z1 = 1.0 - w;
    return z1 * (y1 * (v0 * x1 + v1 * u) + v * (v2 * x1 + v3 * u)) + w * (y1 * (v4 * x1 + v5 * u) + v * (v6 * x1 + v7 * u));
}
float gw_snoise(float3 p)
{
    // precision_correction + compatible_mod(p, 100000) como no Blender (muda a rede para coordenadas negativas)
    float3 pc = 0.5 * float3(abs(p) >= 1000000.0);
    p = p - 100000.0 * floor(p / 100000.0) + pc;
    return 0.9820 * gw_perlin(p);
}
float gw_fbm(float3 p, float detail, float roughness, float lacunarity)
{
    float fscale = 1.0, amp = 1.0, maxamp = 0.0, sum = 0.0;
    int n = (int)detail;
    [loop] for (int i = 0; i <= n; i++) { float t = gw_snoise(fscale * p); sum += t * amp; maxamp += amp; amp *= roughness; fscale *= lacunarity; }
    float rmd = detail - floor(detail);
    if (rmd != 0.0)
    {
        float t = gw_snoise(fscale * p); float sum2 = sum + t * amp;
        return lerp(0.5 * sum / maxamp + 0.5, 0.5 * sum2 / (maxamp + amp) + 0.5, rmd);
    }
    return 0.5 * sum / maxamp + 0.5;
}
// Noise Texture 3D, tipo fBM, normalizado; saída "Fac"
float gw_noise3(float3 co, float detail, float roughness, float lacunarity, float distortion)
{
    detail = clamp(detail, 0.0, 15.0); roughness = max(roughness, 0.0);
    float3 p = co;
    if (distortion != 0.0)
        p += float3(gw_snoise(p + gw_random_vec3_offset(0.0)), gw_snoise(p + gw_random_vec3_offset(1.0)), gw_snoise(p + gw_random_vec3_offset(2.0))) * distortion;
    return gw_fbm(p, detail, roughness, lacunarity);
}

// ---- Noise Texture 2D (M04: "Quebras de pincel" do compositor, coordenada em pixels)
float gw_grad2(uint hash, float x, float y)
{
    uint h = hash & 7u;
    float u = h < 4u ? x : y;
    float v = 2.0 * (h < 4u ? y : x);
    return gw_negate_if(u, h & 1u) + gw_negate_if(v, h & 2u);
}
float gw_perlin2(float2 p)
{
    float2 fl = floor(p); int2 I = int2(fl); float2 f = p - fl;
    float u = gw_fade(f.x), v = gw_fade(f.y);
    uint X = uint(I.x), Y = uint(I.y);
    float v0 = gw_grad2(gw_hash_uint2(X,      Y     ), f.x,       f.y);
    float v1 = gw_grad2(gw_hash_uint2(X + 1u, Y     ), f.x - 1.0, f.y);
    float v2 = gw_grad2(gw_hash_uint2(X,      Y + 1u), f.x,       f.y - 1.0);
    float v3 = gw_grad2(gw_hash_uint2(X + 1u, Y + 1u), f.x - 1.0, f.y - 1.0);
    return (1.0 - v) * ((1.0 - u) * v0 + u * v1) + v * ((1.0 - u) * v2 + u * v3);
}
float gw_snoise2(float2 p)
{
    float2 pc = 0.5 * float2(abs(p) >= 1000000.0);
    p = p - 100000.0 * floor(p / 100000.0) + pc;
    return 0.6616 * gw_perlin2(p);
}
float gw_fbm2(float2 p, float detail, float roughness, float lacunarity)
{
    float fscale = 1.0, amp = 1.0, maxamp = 0.0, sum = 0.0;
    int n = (int)detail;
    [loop] for (int i = 0; i <= n; i++) { float t = gw_snoise2(fscale * p); sum += t * amp; maxamp += amp; amp *= roughness; fscale *= lacunarity; }
    float rmd = detail - floor(detail);
    if (rmd != 0.0)
    {
        float t = gw_snoise2(fscale * p); float sum2 = sum + t * amp;
        return lerp(0.5 * sum / maxamp + 0.5, 0.5 * sum2 / (maxamp + amp) + 0.5, rmd);
    }
    return 0.5 * sum / maxamp + 0.5;
}
float gw_noise2(float2 co, float detail, float roughness, float lacunarity, float distortion)
{
    detail = clamp(detail, 0.0, 15.0); roughness = max(roughness, 0.0);
    float2 p = co;
    if (distortion != 0.0)
        p += float2(gw_snoise2(p + gw_random_vec3_offset(0.0).xy), gw_snoise2(p + gw_random_vec3_offset(1.0).xy)) * distortion;
    return gw_fbm2(p, detail, roughness, lacunarity);
}

// ---- cor (gpu_shader_common_color_utils.glsl)
float3 gw_rgb_to_hsv(float3 rgb)
{
    float cmax = max(rgb.r, max(rgb.g, rgb.b)), cmin = min(rgb.r, min(rgb.g, rgb.b)), cdelta = cmax - cmin;
    float h = 0.0, s = cmax != 0.0 ? cdelta / cmax : 0.0;
    if (s != 0.0)
    {
        float3 c = (cmax.xxx - rgb) / cdelta;
        if (rgb.r == cmax) h = c.b - c.g; else if (rgb.g == cmax) h = 2.0 + c.r - c.b; else h = 4.0 + c.g - c.r;
        h /= 6.0; if (h < 0.0) h += 1.0;
    }
    return float3(h, s, cmax);
}
float3 gw_hsv_to_rgb(float3 hsv)
{
    float h = hsv.x, s = hsv.y, v = hsv.z;
    if (s == 0.0) return v.xxx;
    if (h == 1.0) h = 0.0;
    h *= 6.0; float i = floor(h); float f = h - i;
    float p = v * (1.0 - s), q = v * (1.0 - (s * f)), t = v * (1.0 - (s * (1.0 - f)));
    if (i == 0.0) return float3(v, t, p); if (i == 1.0) return float3(q, v, p); if (i == 2.0) return float3(p, v, t);
    if (i == 3.0) return float3(p, q, v); if (i == 4.0) return float3(t, p, v); return float3(v, p, q);
}
// Hue/Saturation/Value do Blender
float3 gw_hue_sat(float hue, float sat, float value, float fac, float3 col)
{
    float3 hsv = gw_rgb_to_hsv(col);
    hsv.x = frac(hsv.x + hue + 0.5); hsv.y = saturate(hsv.y * sat); hsv.z = hsv.z * value;
    return lerp(col, gw_hsv_to_rgb(hsv), fac);
}
float gw_map_range(float x, float a, float b, float c, float d) { return lerp(c, d, saturate((x - a) / (b - a))); }
float gw_map_range_smooth(float x, float a, float b, float c, float d) { float t = saturate((x - a) / (b - a)); t = t * t * (3.0 - 2.0 * t); return lerp(c, d, t); }
// Blender -> Unity: (x, y, z)_B = (-x, -z, y)_U  (teste de eixos da M02)
float3 gw_unity_to_blender(float3 u) { return float3(-u.x, -u.z, u.y); }
float3 gw_blender_to_unity(float3 b) { return float3(-b.x, b.z, -b.y); }
#endif
