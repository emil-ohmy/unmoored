// A pool of the Hold's black water (HoldPools; the user, 2026-12-04: "pools of water on the ground that we walk
// through"): a flat surface just over the floor, nearly black, a paler wet rim where it meets the stone, the lamps
// glinting hard-edged off it (the Toon look's stepped light), barely stirring; and rings spreading where anything
// wades through it (_PoolRipples, set by HoldPools: x, z, when, how hard), each bending the surface so the lamps'
// light runs round with it, and drawn faintly pale so it reads even in the dark. The mesh's uv.x: 0 at its middle,
// 1 at its rim.
Shader "MyGame/Pool"
{
    Properties
    {
        _Deep("Deep", Color) = (0.035, 0.038, 0.05, 1)
        _Rim("Rim (wet stone)", Color) = (0.11, 0.11, 0.13, 1)
        _RimWidth("Rim width (0..1 of the radius)", Range(0, 0.5)) = 0.14
        _Sheen("Sheen (the cave's dim light off it)", Color) = (0.09, 0.1, 0.13, 1)
        _Glint("Glint", Color) = (0.85, 0.88, 0.95, 1)
        _GlintSize("Glint size", Range(0.005, 0.3)) = 0.012
        _RingColor("Ripple", Color) = (0.32, 0.34, 0.4, 1)
        _Stir("Stir (its own slow movement)", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+1" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Deep;
            half4 _Rim;
            half _RimWidth;
            half4 _Sheen;
            half4 _Glint;
            half _GlintSize;
            half4 _RingColor;
            half _Stir;
        CBUFFER_END

        float4 _PoolRipples[8]; // (HoldPools: x, z, when it began, how hard; w 0: none)

        float PoolHash(float2 p)
        {
            p = frac(p * float2(0.3183099, 0.3678794) + 0.1);
            p *= 17.0;
            return frac(p.x * p.y * (p.x + p.y));
        }

        float PoolNoise(float2 x)
        {
            float2 i = floor(x);
            float2 f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(PoolHash(i), PoolHash(i + float2(1, 0)), f.x), lerp(PoolHash(i + float2(0, 1)), PoolHash(i + float2(1, 1)), f.x), f.y);
        }
        ENDHLSL

        Pass
        {
            Name "PoolForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.uv = input.uv;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 p = input.positionWS;
                float t = _Time.y;
                // Its own slow stir: the surface's tilt, barely.
                float2 q = p.xz * 1.4 + float2(t * 0.05, -t * 0.04);
                float2 tilt = (float2(PoolNoise(q), PoolNoise(q + 17.3)) - 0.5) * 0.7 * _Stir; // (enough that its glints break into sparkles)
                // The rings: each spreading out from where it began, fading as it goes.
                float ringLight = 0.0;
                [unroll]
                for (int i = 0; i < 8; i++)
                {
                    float4 r = _PoolRipples[i];
                    if (r.w <= 0.0)
                        continue;
                    float age = t - r.z;
                    if (age < 0.0 || age > 2.2)
                        continue;
                    float2 d = p.xz - r.xy;
                    float dist = length(d);
                    float radius = 0.08 + age * 0.75;
                    float fade = (1.0 - age / 2.2) * r.w;
                    for (int k = 0; k < 2; k++) // (two rings, the second a little behind)
                    {
                        float x = (dist - (radius - k * 0.22)) / 0.06;
                        float ring = exp(-x * x) * fade * (k == 0 ? 1.0 : 0.55);
                        tilt += d / max(dist, 1e-3) * ring * 0.5 * (x > 0.0 ? 1.0 : -1.0);
                        ringLight += ring;
                    }
                }
                float3 n = normalize(float3(tilt.x, 1.0, tilt.y));
                half rim = smoothstep(1.0 - _RimWidth - 0.015, 1.0 - _RimWidth + 0.015, input.uv.x);
                half3 base = lerp(_Deep.rgb, _Rim.rgb, rim);
                half3 viewDir = GetWorldSpaceNormalizeViewDir(p);
                // The cave's dim light off it: more as it's seen at a slant.
                half fresnel = pow(1.0 - saturate(dot(n, viewDir)), 3.0);
                half3 color = base + _Sheen.rgb * (0.4 + fresnel) * (1.0 - rim);
                half glintEdge = 1.0 - _GlintSize;
                Light light = GetMainLight(TransformWorldToShadowCoord(p));
                half nh = dot(n, normalize(light.direction + viewDir));
                color += _Glint.rgb * light.color * smoothstep(glintEdge - 0.01, glintEdge + 0.01, nh) * light.shadowAttenuation * 0.3;
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = p;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light lamp = GetAdditionalLight(lightIndex, p, half4(1, 1, 1, 1));
                    half atten = saturate(lamp.distanceAttenuation * lamp.shadowAttenuation * 2.0);
                    half lh = dot(n, normalize(lamp.direction + viewDir));
                    color += _Glint.rgb * lamp.color * atten * smoothstep(glintEdge - 0.01, glintEdge + 0.01, lh);
                    color += base * lamp.color * atten * 0.25; // (the lamp's pool on the water: a little)
                LIGHT_LOOP_END
            #endif
                color += _RingColor.rgb * saturate(ringLight) * (1.0 - rim * 0.5);
                return half4(MixFog(color, input.fogFactor), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4 vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
