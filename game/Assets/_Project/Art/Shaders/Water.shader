// Stylised water for URP: gentle vertex waves, shallow-to-deep colour and a stepped foam band where the water
// meets geometry (from the camera depth texture), toon main light with shadows, fog. At night it reads as water by
// its moving light: small animated ripples break up a cold sky sheen into crisp stepped glints, and every torch or
// lantern throws a shimmering streak across the ripples.
// Renders after opaques (it samples their depth). Needs a subdivided mesh for the waves (see WaterSurface).
Shader "MyGame/Water"
{
    Properties
    {
        _DeepColor("Deep Color", Color) = (0.14, 0.3, 0.35, 1)
        _ShallowColor("Shallow Color", Color) = (0.28, 0.5, 0.52, 1)
        _FoamColor("Foam Color", Color) = (0.86, 0.9, 0.88, 1)
        _ShadowTint("Shadow Tint", Color) = (0.74, 0.71, 0.88, 1)
        _DepthFade("Depth Fade (m)", Float) = 1.6
        _FoamDistance("Foam Distance (m)", Float) = 0.25
        _WaveHeight("Wave Height (m)", Float) = 0.05
        _WaveLength("Wave Length (m)", Float) = 3.5
        _WaveSpeed("Wave Speed", Float) = 0.8
        _LampReflection("Lamp Pool", Range(0, 3)) = 0.2
        _LampSpecular("Lamp Streaks", Range(0, 6)) = 2.2
        _LampShininess("Lamp Streak Sharpness", Float) = 30
        _RippleScale("Ripple Scale (per m)", Float) = 2.2
        _RippleSpeed("Ripple Speed", Float) = 0.35
        _RippleStrength("Ripple Strength", Float) = 0.12
        _SkyColor("Sky Reflection", Color) = (0.12, 0.17, 0.26, 1)
        _SheenDir("Sheen Direction", Vector) = (0, 0.5, 1, 0)
        _GlintColor("Glint Colour", Color) = (0.25, 0.32, 0.43, 1)
        _GlintThreshold("Glint Threshold", Range(0.8, 1)) = 0.992
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" }

        Pass
        {
            Name "WaterForward"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _FoamColor;
                half4 _ShadowTint;
                float _DepthFade;
                float _FoamDistance;
                float _WaveHeight;
                float _WaveLength;
                float _WaveSpeed;
                half _LampReflection;
                half _LampSpecular;
                float _LampShininess;
                float _RippleScale;
                float _RippleSpeed;
                float _RippleStrength;
                half4 _SkyColor;
                float4 _SheenDir;
                half4 _GlintColor;
                half _GlintThreshold;
            CBUFFER_END

            // The Hall of the Last Hour with its time stopped (HallTime): what isn't in time is drained to a cold grey,
            // its own colour only (light and glow keep theirs: lantern pools stay warm, the Soured's eyes green). Set going
            // again, the colour comes back in a wave out from its engine. Outside the Hall these are all 0: no effect.
            half _HallStill;      // 0..1, everywhere
            float4 _HallWave;     // xyz the wave's centre, w its radius (colour back within it)
            half _HallWaveOn;
            half _HallWaveWidth;
            half4 _HallStillTint;
            float4 _HallPockets[4]; // xyz a pocket of time's centre, w its reach (TimePocket)
            half _HallPocketCount;

            half HallStillness(float3 positionWS)
            {
                half s = _HallStill;
                if (_HallWaveOn > 0.5)
                {
                    float d = distance(positionWS.xz, _HallWave.xz);
                    s = max(s, smoothstep(_HallWave.w - _HallWaveWidth, _HallWave.w, d));
                }
                // Pockets of time round machines set going (TimePocket): colour back within each, a storey up and down.
                for (int i = 0; i < 4; i++)
                {
                    if (i >= (int)_HallPocketCount)
                        break;
                    float4 p = _HallPockets[i];
                    float r = distance(positionWS.xz, p.xz);
                    half outside = max(smoothstep(p.w - 0.9, p.w, r), smoothstep(3.5, 4.0, abs(positionWS.y - p.y)));
                    s = min(s, outside);
                }
                return s;
            }

            half _HallStillContrast; // (the grey a little harder: an old photograph)

            half3 Stilled(half3 colour, half still)
            {
                half l = dot(colour, half3(0.3, 0.59, 0.11));
                l = max(0.0, 0.18 + (l - 0.18) * _HallStillContrast);
                return lerp(colour, l * _HallStillTint.rgb, still);
            }

            // Something in the water (WaterOmens, the Hub's, 2026-12-04; the user: "sometimes you see something in the
            // water very vaguely, perhaps a enourmous closed eye... hinting of something beyond"): drawn into the surface
            // itself, wobbling with its ripples like a reflection, under everything that stands in the water. Never
            // explained (docs/notes/story.md). Outside the Hub these are all 0: nothing.
            float4 _Omen;        // xz its centre, z its size (m: the eye's half-width), w how strongly it shows (0..1)
            float4 _OmenShape;   // x its kind (0 an eye, 1 a ring of them, 2 a long shape passing beneath), y its
                                 // turn (radians), z how far the eyes are open (0 shut, 1 open), w the time
            half4 _OmenPale;     // what the lid catches of the sky (added)
            half4 _OmenGlow;     // what shows between parted lids

            // An eye, its corners at x = -1 and 1. Shut, the lids meet along a line bowed downward, lashes hanging from it,
            // a crease above. Open (0..1), they draw apart: inside, a pale cold iris with fine rays, a dark slit of a
            // pupil, and the lashes lift. fill: the lids' surface; ink: the dark lines; glow: what shows between the lids.
            // (2026-12-04, the user: shut only, "Doesn't really look like an eye though, more like a circle. Can we make
            // it so it opens the eye, then closes it again and fades away")
            void OmenEye(float2 p, float open, float soft, inout half fill, inout half ink, inout half glow)
            {
                float w = saturate(1.0 - p.x * p.x);
                float slit = -0.10 * w;
                float up = slit + 0.46 * pow(w, 0.75);
                float lo = slit - 0.24 * pow(w, 0.85);
                float o = smoothstep(0.0, 1.0, open);
                float upEdge = slit + o * 0.34 * pow(w, 0.9);  // the upper lid's edge, drawn up
                float loEdge = slit - o * 0.14 * pow(w, 0.9);  // the lower lid's, drawn down
                half inside = smoothstep(-soft * 3.0, soft * 3.0, up - p.y) * smoothstep(-soft * 3.0, soft * 3.0, p.y - lo) * smoothstep(1.0, 0.92, abs(p.x));
                half hole = o > 0.001 ? smoothstep(-soft, soft, upEdge - p.y) * smoothstep(-soft, soft, p.y - loEdge) * step(abs(p.x), 0.98) : 0.0;
                fill = max(fill, inside * (0.45 + 0.55 * smoothstep(lo, up, p.y)) * (1.0 - hole));
                ink = max(ink, (1.0 - smoothstep(0.0, soft, abs(p.y - upEdge) - 0.006 - 0.02 * w)) * step(abs(p.x), 1.0));
                ink = max(ink, 0.7 * (1.0 - smoothstep(0.0, soft, abs(p.y - loEdge) - 0.004 - 0.01 * w)) * step(abs(p.x), 1.0));
                float crease = slit + 0.62 * pow(w, 0.7) + 0.02;
                ink = max(ink, 0.55 * (1.0 - smoothstep(0.0, soft * 1.5, abs(p.y - crease) - 0.006)) * smoothstep(0.95, 0.7, abs(p.x)));
                // the lashes: fifteen strokes from the upper lid's edge, splayed outward; hanging shut, lifting open
                const float n = 15.0;
                float cell = floor((p.x * 0.5 + 0.5) * n);
                float cx = ((cell + 0.5) / n) * 2.0 - 1.0;
                float cw = saturate(1.0 - cx * cx);
                float2 q = float2(p.x - cx, p.y - (-0.10 * cw + o * 0.34 * pow(cw, 0.9)));
                float len = 0.14 * sqrt(cw);
                float2 dir = normalize(float2(cx * 0.55, lerp(-1.0, 0.8, o)));
                float t = clamp(dot(q, dir), 0.0, len);
                float lash = 1.0 - smoothstep(0.0, soft, length(q - dir * t) - 0.012 * (1.0 - t / max(len, 1e-3)));
                ink = max(ink, lash * step(abs(p.x), 0.96));
                // between the lids: the eye itself, looking up
                float2 e = p - float2(0.0, slit + o * 0.09);
                float r = length(e);
                half iris = 1.0 - smoothstep(0.24, 0.24 + soft, r);
                half pupil = 1.0 - smoothstep(0.10, 0.10 + soft, length(e * float2(2.6, 1.0)));
                half rays = 0.7 + 0.3 * sin(atan2(e.y, e.x) * 26.0);
                glow = max(glow, hole * (iris * (1.0 - pupil) * lerp(0.55, 1.0, rays * smoothstep(0.08, 0.22, r)) + (1.0 - iris) * 0.22));
                ink = max(ink, hole * max(pupil, 0.8 * (1.0 - smoothstep(0.0, soft, abs(r - 0.24) - 0.008))));
            }

            // Its shape at a point on the water: fill, ink, glow.
            half3 Omen(float2 xz)
            {
                float2 d = (xz - _Omen.xy) / _Omen.z;
                float s = sin(_OmenShape.y), c = cos(_OmenShape.y);
                float2 p = float2(d.x * c + d.y * s, -d.x * s + d.y * c);
                float t = _OmenShape.w;
                p.y += 0.012 * sin(p.x * 7.0 + t * 0.9); // (slow, as if seen through deep water)
                half fill = 0, ink = 0, glow = 0;
                const float soft = 0.025;
                if (_OmenShape.x < 0.5)
                    OmenEye(p, _OmenShape.z, soft, fill, ink, glow);
                else if (_OmenShape.x < 1.5)
                {
                    // nine eyes round a ring, lying along it
                    const float k = 9.0;
                    float a = atan2(p.y, p.x);
                    float at = round(a / (6.2831853 / k)) * (6.2831853 / k);
                    float2 centre = 0.7 * float2(cos(at), sin(at));
                    float2 r = p - centre;
                    float rs = sin(at + 1.5707963), rc = cos(at + 1.5707963);
                    float2 q = float2(r.x * rc + r.y * rs, -r.x * rs + r.y * rc) / 0.17;
                    OmenEye(q, saturate(_OmenShape.z * 2.0 - frac(at / 6.2831853)), soft / 0.17, fill, ink, glow); // (they open one after another round the ring)
                }
                else
                {
                    // something long passing beneath: broad near its head, a long thin tail, its edges stirring
                    float width = 0.17 * sqrt(saturate(1.0 - p.x * p.x)) * lerp(0.2, 1.0, smoothstep(-1.0, 0.45, p.x));
                    float edge = abs(p.y + 0.025 * sin(p.x * 5.0 - t * 1.3)) - width;
                    fill = smoothstep(soft * 2.0, -soft * 2.0, edge) * 0.75;
                }
                half rim = 1.0 - smoothstep(0.85, 1.25, length(p)); // (it fades out at its edges, never a hard border)
                return half3(fill, ink, glow) * rim;
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            // Two crossing sine waves; returns height and its x/z slope.
            float3 Wave(float2 p)
            {
                float k = 6.2831853 / _WaveLength;
                float t = _Time.y * _WaveSpeed;
                float a = k * (p.x * 0.8 + p.y * 0.6) + t;
                float b = k * 1.3 * (p.x * -0.5 + p.y * 0.87) + t * 1.4;
                float h = _WaveHeight * (sin(a) + 0.6 * sin(b));
                float dx = _WaveHeight * k * (0.8 * cos(a) + 0.6 * 1.3 * -0.5 * cos(b));
                float dz = _WaveHeight * k * (0.6 * cos(a) + 0.6 * 1.3 * 0.87 * cos(b));
                return float3(h, dx, dz);
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }

            // Small ripples: two layers of noise drifting different ways.
            float Ripples(float2 p)
            {
                float t = _Time.y * _RippleSpeed;
                float2 q = p * _RippleScale * float2(0.45, 1.6); // stretched sideways: light breaks into thin horizontal streaks
                return ValueNoise(q + float2(t, t * 0.6)) * 0.6 + ValueNoise(q * 2.3 + float2(-t * 0.8, t * 1.1)) * 0.4;
            }

            float3 RippleNormal(float3 waveNormal, float2 p)
            {
                const float e = 0.04;
                float h = Ripples(p);
                float dx = (Ripples(p + float2(e, 0)) - h) / e;
                float dz = (Ripples(p + float2(0, e)) - h) / e;
                return normalize(waveNormal + float3(-dx, 0, -dz) * _RippleStrength);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 wave = Wave(positionWS.xz);
                positionWS.y += wave.x;
                output.positionWS = positionWS;
                output.normalWS = normalize(float3(-wave.y, 1.0, -wave.z));
                output.positionCS = TransformWorldToHClip(positionWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float surfaceDepth = -TransformWorldToView(input.positionWS).z;
                float below = max(0.0, sceneDepth - surfaceDepth);

                half3 water = lerp(_ShallowColor.rgb, _DeepColor.rgb, saturate(below / _DepthFade));

                // Foam: a stepped band whose edge wobbles slowly.
                float wobble = 0.25 * sin(input.positionWS.x * 2.3 + _Time.y * 1.1) * sin(input.positionWS.z * 1.9 - _Time.y * 0.8);
                half foam = step(below, _FoamDistance * (1.0 + wobble));

                float3 normalWS = RippleNormal(normalize(input.normalWS), input.positionWS.xz);
                float3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float3 reflected = reflect(-viewWS, normalWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half lit = smoothstep(0.35, 0.65, light.shadowAttenuation) * smoothstep(0.0, 0.1, dot(normalWS, light.direction));
                half still = HallStillness(input.positionWS);
                half3 albedo = lerp(water, _FoamColor.rgb, foam);
                half3 color = albedo * lerp(_ShadowTint.rgb, 1.0, lit) * light.color * 0.85 + albedo * SampleSH(normalWS) * 0.35;

                // The night sky on the surface: a cold sheen the ripples break up, and crisp glints where they catch it.
                half facing = dot(reflected, normalize(_SheenDir.xyz));
                half fresnel = pow(1.0 - saturate(dot(normalWS, viewWS)), 3.0);
                half sheen = smoothstep(0.85, 0.99, facing);
                half glint = step(_GlintThreshold, facing) * (1.0 - foam);
                color += _SkyColor.rgb * (0.2 + fresnel + 0.25 * sheen) * (1.0 - foam) + _GlintColor.rgb * glint * lerp(0.35, 1.0, lit);

            #if defined(_ADDITIONAL_LIGHTS)
                // Lantern reflections: a glint on the water close to each light.
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = screenUV;
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light lamp = GetAdditionalLight(lightIndex, input.positionWS, half4(1, 1, 1, 1));
                    half atten = saturate(lamp.distanceAttenuation);
                    half pool = atten * atten; // a soft pool close to the light
                    // A streak of its light across the ripples (stepped, like the rest of the shading).
                    half streak = pow(saturate(dot(reflected, lamp.direction)), _LampShininess);
                    streak = smoothstep(0.25, 0.45, streak) * saturate(atten * 4.0) * (1.0 - foam);
                    color += lamp.color * (pool * _LampReflection * (0.35 + 0.65 * albedo) + streak * _LampSpecular * saturate(atten * 2.0 + 0.1));
                LIGHT_LOOP_END
            #endif

                if (_Omen.w > 0.001)
                {
                    // (wobbled by the ripples, as a reflection is; under the foam, never on it)
                    half3 omen = Omen(input.positionWS.xz + normalWS.xz * 0.9) * _Omen.w * (1.0 - foam);
                    color += _OmenPale.rgb * omen.x * (1.0 - omen.y);
                    color *= 1.0 - 0.7 * omen.y;
                    color += _OmenGlow.rgb * omen.z;
                }

                return half4(Stilled(MixFog(color, input.fogFactor), still), 1.0); // (time stopped: all of it grey)
            }
            ENDHLSL
        }
    }
}
