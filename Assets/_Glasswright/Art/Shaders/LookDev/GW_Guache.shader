// GlassWright · LookDev (M03) · pintura da oficina portada do Blender (GlassWright_33_Guache.blend, cena "04 • Jogo").
// Reproduz, por material, a cadeia que chega ao Base Color do Principled:
//   base  = Noise(Object|Generated × vetor) -> ColorRamp  |  imagem uv0 × tinta  |  cor
//   × rampa de Altura (Generated.z)          ("Cor rebatida", "Sombra fria • luz na borda")
//   + toque de mel nas arestas superiores    ("Desgaste interrompido")
//   -> HP • Oficina | pincel seco            (Generated, Layer Weight Facing: depende da câmera)
//   -> Guache Lite • Pinceladas + Guache VIII (pincéis em textura, plano dominante do objeto, relevo)
// Coordenadas: Object = positionOS convertido para os eixos do Blender; Generated = uv2.xy + uv3.x (gravado no export, b16).
// _GW_Debug (global, não salvo): 0 normal · 1 só cor (sem luz) · 2 sem Guache · 3 sem Guache e HP · 4 cor lisa da M02.
Shader "Glasswright/LookDev/GW_Guache"
{
    Properties
    {
        [Header(Base)]
        _FlatColor ("Cor lisa M02 (debug 4)", Color) = (0.5, 0.5, 0.5, 1)
        [Enum(Cor,0,Ruido,1,Imagem,2)] _BaseMode ("Base", Float) = 0
        [ToggleUI] _OcreVertex ("HP Ocre · cores do FBX", Float) = 0
        [ToggleUI] _Garden ("Jardim · fundo pintado", Float) = 0
        [Enum(Desligado,0,Nogueira,1,Caramelo,2,Linho,3)] _BoardFinish ("Encomendas · acabamento", Float) = 0
        _BaseColor ("Cor", Color) = (0.5, 0.5, 0.5, 1)
        [NoScaleOffset] _RampTex ("Rampa da base (sRGB)", 2D) = "white" {}
        [Enum(Object,0,Generated,1)] _NoiseCoord ("Coordenada do ruído", Float) = 0
        _NoiseScale ("Ruído · escala xyz (eixos Blender)", Vector) = (1, 1, 1, 0)
        _NoiseParams ("Ruído · detail, roughness, lacunarity, distortion", Vector) = (2, 0.5, 2, 0)
        _BaseMap ("Imagem (uv0)", 2D) = "white" {}
        [HDR] _BaseTint ("Tinta (Multiply com cor constante)", Color) = (1, 1, 1, 1)
        _ImgRamp ("Imagem passa pela rampa", Float) = 0
        [Header(Altura)]
        _HeightOn ("Rampa de altura", Float) = 0
        [NoScaleOffset] _HeightRamp ("Rampa de altura (sRGB)", 2D) = "white" {}
        _HeightFac ("Altura · fator", Range(0, 1)) = 0
        [Header(Mel nas arestas)]
        _MelOn ("Mel", Float) = 0
        _MelColor ("Mel · cor (soma)", Color) = (0, 0, 0, 1)
        _MelT ("Mel · limiar ruído, limiar altura", Vector) = (0.475, 0.965, 0, 0)
        [Header(HP pincel seco)]
        _HPOn ("Pincel seco", Float) = 0
        _HPRealce ("Realce", Float) = 0
        _HPPatina ("Pátina", Float) = 0
        _HPVeio ("Veio (eixos Blender)", Vector) = (1, 1, 1, 0)
        [Header(Guache Lite)]
        _GOn ("Guache", Float) = 0
        [NoScaleOffset] _BrushDry ("Pincel seco (linear)", 2D) = "grey" {}
        [NoScaleOffset] _BrushWet ("Pincel úmido (linear)", 2D) = "grey" {}
        [NoScaleOffset] _BrushNormal ("Pincel normal+altura (linear)", 2D) = "bump" {}
        _G1 ("Intensidade, Density, Stretch, Wet", Vector) = (0.8, 0.93, 1, 0.18)
        _G2 ("Giro (graus), Escala, Aspereza, Rugosidade por traço", Vector) = (0, 1, 0.6, 0.5)
        _G3 ("Variação de matiz, Matiz, Relevo, Corpo da tinta", Vector) = (14, 0, 0.2, 0.6)
        _G4 ("Sulcos das cerdas, Alisar com Wet, Carga de pigmento, Peso cor", Vector) = (0.5, 0.8, 0.5, 0.58)
        _G5 ("Peso rugosidade, Peso normal, Usar UV, -", Vector) = (0.34, 0.37, 0, 0)
        [Header(Superficie)]
        _Rough ("Rugosidade", Range(0, 1)) = 0.5
        _RoughMR ("Rugosidade pelo ruído: min, max, liga", Vector) = (0.5, 0.5, 0, 0)
        _Metal ("Metálico", Range(0, 1)) = 0
        _Spec ("Specular IOR Level (Blender)", Range(0, 1)) = 0.5
        _Emis ("Emissão (força)", Float) = 0
        [Enum(Cor antes do pincel seco,0,Cor constante,1,Rampa x cor com Guache,2)] _EmisMode ("Emissão (M04)", Float) = 0
        [HDR] _EmisColor ("Emissão · cor (modos 1 e 2)", Color) = (1, 1, 1, 1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Render Face", Float) = 0
        [Header(Compositor M04)]
        _HPTinta ("HP_Tinta (AOV do Blender: R peso, G canto, B manhã)", Color) = (0, 0, 0, 0)
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
        float4 _FlatColor; float _BaseMode; float4 _BaseColor; float _NoiseCoord; float4 _NoiseScale; float4 _NoiseParams;
        float4 _BaseMap_ST; float4 _BaseTint; float _ImgRamp;
        float _HeightOn; float _HeightFac; float _MelOn; float4 _MelColor; float4 _MelT;
        float _HPOn; float _HPRealce; float _HPPatina; float4 _HPVeio;
        float _GOn; float4 _G1; float4 _G2; float4 _G3; float4 _G4; float4 _G5;
        float _Rough; float4 _RoughMR; float _Metal; float _Spec; float _Emis; float _Cull;
        float _EmisMode; float4 _EmisColor; float4 _HPTinta;
        float _OcreVertex; float _Garden; float _BoardFinish;
    CBUFFER_END
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #define _SPECULAR_SETUP 1
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fog
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "GW_GuacheNoise.hlsl"

            TEXTURE2D(_RampTex); TEXTURE2D(_HeightRamp); TEXTURE2D(_BaseMap);
            TEXTURE2D(_BrushDry); TEXTURE2D(_BrushWet); TEXTURE2D(_BrushNormal);
            SAMPLER(sampler_linear_clamp); SAMPLER(sampler_linear_repeat); SAMPLER(sampler_BaseMap);
            float _GW_Debug;   // global (Shader.SetGlobalFloat), fora do CBUFFER

            struct Attributes
            {
                float4 ocre : COLOR;
                float4 positionOS : POSITION; float3 normalOS : NORMAL;
                float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; float2 uv3 : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float3 ocre : TEXCOORD8;
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionOS : TEXCOORD2;
                float2 uv0 : TEXCOORD3; float3 gen : TEXCOORD4; float fogFactor : TEXCOORD5;
                DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 6);
            #ifdef USE_APV_PROBE_OCCLUSION
                float4 probeOcclusion : TEXCOORD7;
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS; o.positionOS = v.positionOS.xyz;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv0 = v.uv0; o.gen = float3(v.uv2, v.uv3.x);
                o.ocre = SRGBToLinear(v.ocre.rgb);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                OUTPUT_LIGHTMAP_UV(v.uv1, unity_LightmapST, o.staticLightmapUV);
            #ifdef USE_APV_PROBE_OCCLUSION
                OUTPUT_SH4(p.positionWS, o.normalWS, GetWorldSpaceNormalizeViewDir(p.positionWS), o.vertexSH, o.probeOcclusion);
            #else
                float4 probeOcc = 0;
                OUTPUT_SH4(p.positionWS, o.normalWS, GetWorldSpaceNormalizeViewDir(p.positionWS), o.vertexSH, probeOcc);
            #endif
                return o;
            }

            // Bump do Blender (node_bump): height derivada em tela, distância em metros
            float3 BlenderBump(float3 N, float3 P, float h, float strength, float dist)
            {
                float3 dPdx = ddx(P), dPdy = ddy(P);
                float3 Rx = cross(dPdy, N), Ry = cross(N, dPdx);
                float det = dot(dPdx, Rx);
                float3 surfgrad = ddx(h) * Rx + ddy(h) * Ry;
                float3 r = normalize(abs(det) * N - dist * sign(det) * surfgrad);
                return normalize(lerp(N, r, max(strength, 0.0)));
            }

            struct Paint { float3 albedo; float3 normalWS; float rough; float3 emission; };

            Paint Evaluate(Varyings i, float3 N, float3 V)
            {
                Paint s; s.normalWS = N; s.emission = 0;
                float dbg = _GW_Debug;
                float3 pB = gw_unity_to_blender(i.positionOS);       // coordenada Object do Blender
                float3 gen = i.gen;                                  // Generated do Blender
                float3 col; float baseNoise = 0.5;
                if (dbg > 3.5) { s.albedo = _FlatColor.rgb; s.rough = _Rough; return s; }
                // ---- base
                if (_BaseMode < 0.5) col = _BaseColor.rgb;
                else if (_BaseMode < 1.5)
                {
                    float3 co = (_NoiseCoord > 0.5 ? gen : pB) * _NoiseScale.xyz;
                    baseNoise = gw_noise3(co, _NoiseParams.x, _NoiseParams.y, _NoiseParams.z, _NoiseParams.w);
                    col = SAMPLE_TEXTURE2D_LOD(_RampTex, sampler_linear_clamp, float2(baseNoise * (255.0 / 256.0) + 0.5 / 256.0, 0.5), 0).rgb;
                }
                else
                {
                    float3 img = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv0 * _BaseMap_ST.xy + _BaseMap_ST.zw).rgb;
                    if (_ImgRamp > 0.5)
                    {
                        float f = dot(img, float3(0.2126, 0.7152, 0.0722));
                        img = SAMPLE_TEXTURE2D_LOD(_RampTex, sampler_linear_clamp, float2(f * (255.0 / 256.0) + 0.5 / 256.0, 0.5), 0).rgb;
                    }
                    col = img;
                }
                if (_OcreVertex > 0.5) col = i.ocre;
                if (_Garden > 0.5)
                {
                    // Manchas fixas no mundo, inclusive ao trocar de câmera.
                    float patchTone = gw_noise3(i.positionWS * float3(5,7,5), 2, 0.55, 2, 0.2);
                    float leaf = gw_noise3(i.positionWS * float3(21,32,19), 1, 0.45, 2, 0);
                    float light = smoothstep(0.29,0.72,lerp(patchTone,leaf,0.36));
                    col = lerp(col,float3(0.28,0.39,0.21),0.37) * lerp(0.26,1.64,light);
                    col += float3(0.26,0.215,0.10) * smoothstep(0.52,0.72,leaf);
                }
                // Só nos materiais lisos do quadro. As ilustrações mantêm seu atlas.
                if (_BoardFinish > 0.5)
                {
                    float3 p = i.positionOS;
                    float3 axis = abs(N);
                    float3 grain = axis.z > 0.7 ? float3(66,5,72) : float3(68,78,4);
                    if (_BoardFinish > 1.5) grain = float3(88,11,88);
                    if (_BoardFinish > 2.5) grain = float3(128,128,128);
                    float body = gw_noise3(p*grain,2,0.54,2,0.32);
                    float dry = gw_noise3(p*grain*3.1,1,0.5,2,0.12);
                    float shade = lerp(0.42,1.36,smoothstep(0.27,0.72,body*0.68+dry*0.32));
                    if (_BoardFinish < 1.5) col *= float3(0.94,0.71,0.64)*shade;
                    else if (_BoardFinish < 2.5)
                    {
                        float facing = saturate(abs(dot(N,V)));
                        col *= float3(1.12,0.75,0.48) * shade * (0.30+0.88*facing);
                    }
                    else col *= lerp(0.83,1.14,body);
                }
                float3 raw = col;
                col *= _BaseTint.rgb;                                   // Multiply(s) com cor constante na cadeia
                // ---- rampa de altura (MixRGB Multiply)
                if (_HeightOn > 0.5)
                {
                    float3 hr = SAMPLE_TEXTURE2D_LOD(_HeightRamp, sampler_linear_clamp, float2(saturate(gen.z) * (255.0 / 256.0) + 0.5 / 256.0, 0.5), 0).rgb;
                    col = lerp(col, col * hr, _HeightFac);
                }
                // ---- toque de mel nas arestas superiores (MixRGB Add)
                if (_MelOn > 0.5) col += (baseNoise > _MelT.x ? 1.0 : 0.0) * (gen.z > _MelT.y ? 1.0 : 0.0) * _MelColor.rgb;
                s.emission = _EmisMode < 0.5 ? col * _Emis : (_EmisMode < 1.5 ? _EmisColor.rgb * _Emis : raw * _EmisColor.rgb * _Emis);
                s.rough = _RoughMR.z > 0.5 ? lerp(_RoughMR.x, _RoughMR.y, baseNoise) : _Rough;
                // ---- HP • Oficina | pincel seco
                if (_HPOn > 0.5 && dbg < 2.5)
                {
                    float nv = gw_noise3(gen * _HPVeio.xyz, 1.1, 0.37, 2.0, 0.31);
                    float falhas = saturate((nv - 0.476) / (0.539 - 0.476));
                    float3 d = abs(gen - 0.5);
                    float arestas = max(max(min(d.x, d.y), min(d.y, d.z)), min(d.x, d.z));
                    float fio = gw_map_range(arestas, 0.475, 0.498, 0.0, 1.0);
                    float facing = 1.0 - abs(dot(V, N));                     // Layer Weight Facing, blend 0,5
                    float perfil = gw_map_range(facing, 0.76, 0.97, 0.0, 0.58);
                    float carga = max(fio, perfil) * falhas * _HPRealce;
                    float veladura = gw_map_range(gen.z, 0.015, 0.35, 1.0, 0.0) * _HPPatina;
                    col = lerp(col, col * float3(0.6, 0.64, 0.79), veladura);  // sombra de índigo
                    float tons = gw_map_range(nv, 0.32, 0.69, 0.0, 0.19);
                    col = lerp(col, col * float3(0.57, 0.51, 0.47), tons);     // meios tons
                    col = col + carga * float3(0.17, 0.089, 0.035);           // luz de palha
                }
                // ---- Guache Lite • Pinceladas (+ Guache VIII)
                if (_GOn > 0.5 && dbg < 1.5)
                {
                    float intens = _G1.x, dens = _G1.y, stretch = _G1.z, wet = _G1.w;
                    float giro = radians(_G2.x), escala = _G2.y, asp = _G2.z, rugTraco = _G2.w;
                    float varMatiz = _G3.x, matiz = _G3.y, relevo = _G3.z, corpo = _G3.w;
                    float sulcos = _G4.x, alisar = _G4.y, cargaPig = _G4.z, pesoCor = _G4.w;
                    float pesoRug = _G5.x, pesoNrm = _G5.y, usarUV = _G5.z;
                    float3 tn = abs(cross(ddx(pB), ddy(pB)));                 // True Normal no espaço do objeto (Blender)
                    float m052 = tn.z > max(tn.x, tn.y) ? 1.0 : 0.0;
                    float m053 = tn.x > tn.y ? 1.0 : 0.0;
                    float2 plano = m052 > 0.5 ? pB.xy : (m053 > 0.5 ? pB.yz : pB.xz);
                    if (usarUV > 0.5) plano = i.uv0;
                    float2 q = plano * escala; float sg, cg; sincos(giro, sg, cg);
                    q = float2(q.x * cg - q.y * sg, q.x * sg + q.y * cg);
                    float2 uvb = q * float2(1.0, 1.0 / stretch);
                    float4 dry = SAMPLE_TEXTURE2D(_BrushDry, sampler_linear_repeat, uvb);
                    float4 wetT = SAMPLE_TEXTURE2D(_BrushWet, sampler_linear_repeat, uvb);
                    float4 nrm = SAMPLE_TEXTURE2D(_BrushNormal, sampler_linear_repeat, uvb);
                    float cob = gw_map_range_smooth(dens - dry.a, -0.04, 0.04, 0.0, 1.0);
                    float3 traco = lerp(0.5.xxx, lerp(dry.rgb, wetT.rgb, wet), cob);
                    float aspLocal = max(saturate((saturate(traco.r * 1.12 - 0.06) - 0.5) * rugTraco + asp), 0.105);
                    float marca = traco.g * 1.57 + (traco.b * -0.43 - 0.57);
                    float tom = (marca * varMatiz + matiz) * 0.00278 + 0.5;
                    col = gw_hue_sat(tom, 1.0, marca * cargaPig + 1.0, intens * pesoCor, col);  // Hue do nó: 0,5 = neutro
                    if (_EmisMode > 1.5)                                        // vitral: a emissão passa pelo mesmo HSV do Guache
                        s.emission = gw_hue_sat(tom, 1.0, marca * cargaPig + 1.0, intens * pesoCor, raw * _EmisColor.rgb) * _Emis;
                    s.rough = lerp(s.rough, aspLocal, intens * pesoRug);
                    // relevo: normal da tinta no plano dominante + bump do corpo da tinta
                    float m083 = relevo * (1.0 - alisar * wet);
                    float m085 = m083 * cob * sulcos;
                    float3 tv = float3(nrm.r - 0.5, (nrm.g - 0.5) / stretch, nrm.b - 0.5);
                    float2 tr = float2(tv.x * cg + tv.y * sg, -tv.x * sg + tv.y * cg);         // giro invertido
                    float3 vB = m052 > 0.5 ? float3(tr, tv.z) : (m053 > 0.5 ? float3(0, tr.x, tr.y) : float3(tr.x, 0, tr.y));
                    float3 vW = TransformObjectToWorldDir(gw_blender_to_unity(vB), false);
                    float3 Np = normalize(N + (vW - N * dot(N, vW)) * (m085 * 2.0));
                    float h = lerp(0.5, nrm.a, cob);
                    float3 Ng = BlenderBump(Np, i.positionWS, h, m083 * corpo, 0.0038);
                    s.normalWS = normalize(lerp(N, Ng, saturate(intens * pesoNrm)));
                }
                s.albedo = col;
                return s;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 N = normalize(i.normalWS); N = front ? N : -N;
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Paint s = Evaluate(i, N, V);
                if (_GW_Debug > 0.5 && _GW_Debug < 1.5) return half4(s.albedo, 1);

                InputData d = (InputData)0;
                d.positionWS = i.positionWS; d.positionCS = i.positionCS; d.normalWS = s.normalWS; d.viewDirectionWS = V;
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.fogCoord = i.fogFactor; d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
            #if defined(LIGHTMAP_ON)
                d.bakedGI = SAMPLE_GI(i.staticLightmapUV, i.vertexSH, d.normalWS);
                d.shadowMask = SAMPLE_SHADOWMASK(i.staticLightmapUV);
            #elif defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
                #ifdef USE_APV_PROBE_OCCLUSION
                float4 po = i.probeOcclusion;
                #else
                float4 po = 1;
                #endif
                d.bakedGI = SAMPLE_GI(i.vertexSH, GetAbsolutePositionWS(d.positionWS), d.normalWS, d.viewDirectionWS, i.positionCS.xy, po, d.shadowMask);
            #else
                d.bakedGI = SAMPLE_GI(i.staticLightmapUV, i.vertexSH, d.normalWS);
                d.shadowMask = SAMPLE_SHADOWMASK(i.staticLightmapUV);
            #endif

                SurfaceData sd = (SurfaceData)0;
                float metal = _Metal;
                sd.albedo = s.albedo * (1.0 - metal);
                sd.specular = lerp((0.08 * _Spec).xxx, s.albedo, metal);   // F0 do Principled: 0,08 × Specular IOR Level
                sd.metallic = 0; sd.smoothness = 1.0 - s.rough; sd.occlusion = 1; sd.alpha = 1;
                sd.normalTS = float3(0, 0, 1); sd.emission = s.emission;
                half4 c = UniversalFragmentPBR(d, sd);
                c.rgb = MixFog(c.rgb, d.fogCoord);
                return c;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vertS
            #pragma fragment fragS
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vertS(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 pw = TransformObjectToWorld(v.positionOS.xyz); float3 nw = TransformObjectToWorldNormal(v.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 ld = normalize(_LightPosition - pw);
            #else
                float3 ld = _LightDirection;
            #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(pw, nw, ld)));
            }
            half4 fragS() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vertD
            #pragma fragment fragD
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vertD(A v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformObjectToHClip(v.positionOS.xyz); }
            half fragD() : SV_Target { return 0; }
            ENDHLSL
        }

        // M04 · AOV HP_Tinta do Blender (constante por material), lido pelo compositor de estudo (GwCompositorPass)
        Pass
        {
            Name "GW_HPTinta"
            Tags { "LightMode" = "GW_HPTinta" }
            ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vertA
            #pragma fragment fragA
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vertA(A v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformObjectToHClip(v.positionOS.xyz); }
            // Alfa: 0 sem AOV, 0.5 jardim, 1 demais superfícies.
            half4 fragA() : SV_Target { return half4(_HPTinta.rgb, _Garden > 0.5 ? 0.5 : 1); }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vertN
            #pragma fragment fragN
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Vn { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Vn vertN(A v) { UNITY_SETUP_INSTANCE_ID(v); Vn o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 fragN(Vn i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.normalWS); n = front ? n : -n;
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 oct = PackNormalOctQuadEncode(n); return half4(PackFloat2To888(saturate(oct * 0.5 + 0.5)), 0);
            #else
                return half4(n, 0);
            #endif
            }
            ENDHLSL
        }
    }
    FallBack Off
}
