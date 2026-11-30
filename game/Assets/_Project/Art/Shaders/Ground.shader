// The Hub's ground (the user, 2026-11-18: the ground was "slimy... it blends, there's no distinctness to it"). The
// mesh carries only what the ground is, softly, per vertex (R: worn way, G: shingle, A: what the island's made of:
// 0 turf, 0.5 stone, 1 bare rock; sRGB-encoded, as the FBX carries them). Here, per pixel:
//  - each kind's edge is cut crisp, wandering with a world-space noise (no half-metre smears);
//  - each is flat colour in two or three tones, in crisp patches (turf, dry patches; worn earth; the shore's grey grit;
//    bare rock, lichen) like the rest of the faceted, flat-toned world: no pebbles or cracks drawn on it (they read as
//    tiles, "human made"); the stones lie on it as objects (hub_foliage's "pebbles", "stones");
//  - height and slope do the rest: wet just above the waterline, mud below it, rock where it's steep.
// Lit as MyGame/Toon is (a stepped sun, its shadows, lantern pools, fog), so it sits with everything else.
Shader "MyGame/Ground"
{
    Properties
    {
        _TurfDark("Turf dark", Color) = (0.13, 0.20, 0.11, 1)
        _TurfMid("Turf", Color) = (0.18, 0.26, 0.14, 1)
        _TurfLight("Turf light", Color) = (0.24, 0.32, 0.17, 1)
        _TurfDry("Turf dry", Color) = (0.31, 0.30, 0.19, 1)
        _Dirt("Bare earth", Color) = (0.25, 0.21, 0.17, 1)
        _DirtDark("Bare earth dark", Color) = (0.19, 0.16, 0.13, 1)
        _Earth("Worn earth", Color) = (0.33, 0.27, 0.21, 1)
        _EarthStone("Stones in it", Color) = (0.47, 0.42, 0.36, 1)
        _Pebble1("Shore grit", Color) = (0.50, 0.48, 0.44, 1)
        _Pebble2("Shore grit dark", Color) = (0.44, 0.42, 0.39, 1)
        _Pebble3("Shore grit light", Color) = (0.55, 0.53, 0.48, 1)
        _Gap("Between stones", Color) = (0.20, 0.19, 0.18, 1)
        _Rock("Rock", Color) = (0.30, 0.29, 0.28, 1)
        _RockLight("Rock light", Color) = (0.40, 0.39, 0.37, 1)
        _Lichen("Lichen", Color) = (0.38, 0.41, 0.33, 1)
        _Stone("Stone", Color) = (0.49, 0.47, 0.43, 1)
        _Mud("Mud", Color) = (0.12, 0.12, 0.12, 1)
        _ShadowTint("Shadow Tint", Color) = (0.74, 0.71, 0.88, 1)
        _ShadeThreshold("Shade Threshold", Range(-1, 1)) = 0.05
        _ShadeSoftness("Shade Softness", Range(0.001, 0.5)) = 0.03
        _AmbientStrength("Ambient Strength", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "GroundForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TurfDark, _TurfMid, _TurfLight, _TurfDry, _Dirt, _DirtDark, _Earth, _EarthStone, _Pebble1, _Pebble2, _Pebble3, _Gap;
                half4 _Rock, _RockLight, _Lichen, _Stone, _Mud, _ShadowTint;
                half _ShadeThreshold, _ShadeSoftness, _AmbientStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                half4 kind : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                o.kind = half4(SRGBToLinear(input.color.rgb), input.color.a);
                return o;
            }

            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float2 hash22(float2 p) { float n = hash21(p); return float2(n, hash21(p + n + 17.17)); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), u.x), lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), u.x), u.y);
            }
            float fbm(float2 p) { return vnoise(p) * 0.55 + vnoise(p * 2.07 + 3.1) * 0.3 + vnoise(p * 4.13 + 7.7) * 0.15; }
            // Cells (stones, plates): the distance to the nearest seed, to the next, and the nearest's own number.
            float3 cells(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float d1 = 8, d2 = 8, id = 0;
                [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++)
                {
                    float2 g = float2(x, y);
                    float2 o = hash22(i + g) * 0.8 + 0.1;
                    float d = length(g + o - f);
                    if (d < d1) { d2 = d1; d1 = d; id = hash21(i + g + 0.37); }
                    else if (d < d2) d2 = d;
                }
                return float3(d1, d2, id);
            }
            // A crisp edge, anti-aliased by the pixel's footprint.
            half cut(float v, float edge) { float w = max(fwidth(v), 1e-4) * 0.75; return smoothstep(edge - w, edge + w, v); }

            // Each kind is flat colour in two or three tones, in crisp patches (the world's faceted, flat-toned look:
            // the detail is in what lies on it, the stones and growth, never drawn on the ground).
            // Turf, dark and moody (the user: "darken the green... mix it up... dirt patches, or whole areas of dirt"):
            // three greens in patches, a few dry ones; bare earth breaking through it, in patches and in whole stretches,
            // its edge ragged, the turf darker round it.
            // `green` (the vertex's B, 0..1): bare earth breaks through less (the respite, 2026-11-30, the user: "keep stuff
            // green with some brown").
            half3 Turf(float2 p, half green)
            {
                float patch = fbm(p * 0.22);
                half3 c = patch < 0.42 ? _TurfDark.rgb : (patch < 0.62 ? _TurfMid.rgb : _TurfLight.rgb);
                c = lerp(c, _TurfDry.rgb, cut(fbm(p * 0.13 + 11.0), 0.7) * 0.8);
                float ragged = (vnoise(p * 2.3 + 4.0) - 0.5) * 0.06;
                float bare = max(fbm(p * 0.06 + 31.0) - 0.06 + ragged, fbm(p * 0.3 + 17.0) - 0.09 + ragged * 1.5) - green * 0.45; // (bare stretches now and then, patches here and there: a mix, not a field of dirt)
                c = lerp(c, _TurfDark.rgb * 0.85, cut(bare, 0.57) * 0.7);  // (the turf thinning, darker, at its edge)
                half3 dirt = lerp(_Dirt.rgb, _DirtDark.rgb, cut(fbm(p * 0.5 + 8.0), 0.55));
                return lerp(c, dirt, cut(bare, 0.61));
            }

            half3 Earth(float2 p)
            {
                return lerp(_Earth.rgb, _Earth.rgb * 0.86, cut(fbm(p * 0.45 + 3.0), 0.55));
            }

            half3 Shingle(float2 p)
            {
                float patch = fbm(p * 0.5 + 21.0);
                return patch < 0.45 ? _Pebble2.rgb : (patch < 0.62 ? _Pebble1.rgb : _Pebble3.rgb);
            }

            half3 Rock(float2 p)
            {
                // (four greys since 2026-11-26, a darker one under the three, and lighter blotches: Small Rock all rock, the
                // user: "a real rock, with different shades of grey")
                float patch = fbm(p * 0.28 + 2.0);
                half3 c = patch < 0.33 ? _Rock.rgb * 0.78 : (patch < 0.47 ? _Rock.rgb : (patch < 0.62 ? lerp(_Rock.rgb, _RockLight.rgb, 0.5) : _RockLight.rgb));
                c = lerp(c, c * 1.13, cut(fbm(p * 0.95 + 11.0), 0.68) * 0.7);
                return lerp(c, _Lichen.rgb, cut(fbm(p * 0.6 + 5.0), 0.63) * 0.7);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 pw = input.positionWS;
                float2 p = pw.xz;
                float3 normalWS = normalize(input.normalWS);
                float wander = (fbm(p * 0.7) - 0.5) * 0.55 + (vnoise(p * 3.1) - 0.5) * 0.18;

                // What it's made of: turf, or stone (the steps), or bare rock; then worn ways, then shingle, over it.
                half base = input.kind.a;
                half3 c = base > 0.75 ? Rock(p) : (base > 0.25 ? _Stone.rgb : Turf(p, input.kind.b));
                c = lerp(c, Earth(p), cut(input.kind.r + wander, 0.5) * (base > 0.75 ? 0 : 1));
                c = lerp(c, Shingle(p), cut(input.kind.g + wander * 0.8, 0.5));
                // Steep: rock showing.
                c = lerp(c, Rock(p * 1.7), cut(1 - normalWS.y + wander * 0.15, 0.32));
                // Wet just above the waterline, mud below it.
                float h = pw.y + (vnoise(p * 1.3) - 0.5) * 0.08;
                c *= lerp(1.0, 0.62, 1 - cut(h, 0.16));
                c = lerp(c, _Mud.rgb, 1 - cut(h, -0.25));

                // Lit as Toon is.
                Light light = GetMainLight(TransformWorldToShadowCoord(pw));
                half ndotl = dot(normalWS, light.direction);
                half lit = smoothstep(_ShadeThreshold - _ShadeSoftness, _ShadeThreshold + _ShadeSoftness, ndotl);
                lit *= smoothstep(0.35, 0.65, light.shadowAttenuation);
                half3 color = c * lerp(_ShadowTint.rgb, 1.0, lit) * light.color + c * SampleSH(normalWS) * _AmbientStrength;
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = pw;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light lamp = GetAdditionalLight(lightIndex, pw, half4(1, 1, 1, 1));
                    half facing = smoothstep(0.0, 0.1, dot(normalWS, lamp.direction));
                    half atten = lamp.distanceAttenuation * lamp.shadowAttenuation;
                    half pool = smoothstep(0.03, 0.1, atten) * 0.55 + saturate(atten) * 0.45;
                    color += c * lamp.color * facing * pool;
                LIGHT_LOOP_END
            #endif
                return half4(MixFog(color, input.fogFactor), 1.0);
            }
            ENDHLSL
        }

        UsePass "MyGame/Toon/SHADOWCASTER"
        UsePass "MyGame/Toon/DEPTHONLY"
        UsePass "MyGame/Toon/DEPTHNORMALS"
    }
}
