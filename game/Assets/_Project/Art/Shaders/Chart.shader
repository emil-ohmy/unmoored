// The chart you see while rowing (ChartMap): a round night-chart, north up, centred on the boat. The water is drawn
// here (an ink wash with little hand-drawn wave strokes, fixed to the world so they slide past as you row); the
// islands are the baked art (_Art), each shown only once found: the ink spreads out from where you found it, its front
// glowing gold, and its coast glows a while after. An island not yet found is a dark smudge (ChartMap puts a "?" on
// it). The frame: a dark band, two pale rings, a tick every 10 degrees, longer at the four quarters. The boat is a
// small hull at the centre, pointing where it heads, its wake a trail of fading dots.
Shader "MyGame/Chart"
{
    Properties
    {
        _MainTex ("(UI)", 2D) = "white" {}
        _Art ("Art", 2D) = "black" {}
        _Ids ("Ids", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "False" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            // (Composed in sRGB, as the colours are picked and the art is drawn; turned linear at the end: the project
            // is in linear space.)

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            TEXTURE2D(_Art); SAMPLER(sampler_Art);
            TEXTURE2D(_Ids);
            SamplerState chart_point_clamp_sampler;

            float4 _ChartRect;   // e0, n0, width, height (m)
            float4 _View;        // centre e, n; radius (m); time
            float4 _Boat;        // heading x, z (unit); fade of the glyph; 1: on foot (a dot, not a hull)
            float4 _YouAt;       // where you are (e, n); the glyph's size (disc units)
            float _Far;          // the ids' distance channel's full scale (m)
            float _Reveal[32];    // per island: 0 hidden .. 1 fully inked
            float4 _RevealFrom[32]; // where it was found (e, n), how far its ink has to spread (m)
            float _Glow[32];      // per island: the gold on its coast once found (fades)
            float4 _Wake[12];    // e, n, age 0..1 (1: gone)

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), u.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), u.x), u.y);
            }
            // A line of half-width w (in the same units as d), anti-aliased over aa.
            float stroke(float d, float w, float aa) { return 1 - smoothstep(w - aa, w + aa, abs(d)); }

            static const float3 Water = float3(0.055, 0.075, 0.10);
            static const float3 Pale = float3(0.80, 0.77, 0.68);
            static const float3 Gold = float3(0.95, 0.76, 0.42);
            static const float3 Band = float3(0.045, 0.04, 0.038);
            static const float3 Ink = float3(0.11, 0.09, 0.075);
            static const float3 Hull = float3(0.86, 0.80, 0.66);
            static const float3 Cloak = float3(0.62, 0.17, 0.14);

            float4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float r = length(p);
                float px = fwidth(r);                 // one pixel, in disc units
                float disc = 1 - smoothstep(1 - px * 1.5, 1, r);
                float metres = _View.z;               // the disc's radius in metres
                float2 world = _View.xy + p * metres; // (e, n)
                float mpx = px * metres;              // one pixel in metres

                // ---- The water: an ink wash, stained, with small wave strokes in rows.
                float3 col = Water * (0.85 + 0.3 * vnoise(world * 0.045)) * (0.95 + 0.1 * vnoise(world * 0.4));
                float row = floor(world.y / 2.6);
                float along = world.x / 3.4 + hash(float2(row, 3)) * 7 + _View.w * 0.04;
                float cell = floor(along);
                float t = frac(along);
                float on = step(hash(float2(row, cell)), 0.42) * step(t, 0.42);
                float wave = (frac(world.y / 2.6) - 0.5) * 2.6 - sin(t / 0.42 * 6.2832) * 0.22;
                col = lerp(col, Pale, on * stroke(wave, 0.07, mpx) * 0.16);

                // ---- The islands, as found.
                float2 cuv = (world - _ChartRect.xy) / _ChartRect.zw;
                if (all(cuv > 0) && all(cuv < 1))
                {
                    float4 ids = SAMPLE_TEXTURE2D(_Ids, chart_point_clamp_sampler, cuv);
                    int id = (int)round(ids.r * 255);
                    float shore = ids.g * _Far;
                    if (id > 0 && id <= 32)
                    {
                        int k = id - 1;
                        float4 art = SAMPLE_TEXTURE2D(_Art, sampler_Art, cuv);
                        art.rgb = LinearToSRGB(art.rgb);
                        float reach = _Reveal[k] * _RevealFrom[k].z;
                        float f = distance(world, _RevealFrom[k].xy) + (vnoise(world * 0.35) - 0.5) * 5;
                        float shown = _Reveal[k] >= 1 ? 1 : smoothstep(reach, reach - 2.5, f);
                        // Not found: a dark smudge where it lies, a hint that something's there.
                        float smudge = (1 - smoothstep(-0.5, 3.5, shore)) * (1 - shown);
                        col = lerp(col, col * 0.45, smudge * 0.7);
                        col = lerp(col, art.rgb, art.a * shown);
                        // The spreading front, wet gold ink.
                        float front = (_Reveal[k] < 1) ? (1 - smoothstep(0, 2.2, abs(f - reach))) * smoothstep(9, 0, shore) : 0;
                        col += Gold * front * 0.75;
                        // Found: its coast lit gold a while.
                        float coast = (1 - smoothstep(0.0, 1.4, shore)) * step(0.001, shore);
                        col = lerp(col, Gold, coast * _Glow[k] * shown * 0.85);
                        col += Gold * _Glow[k] * shown * art.a * 0.08;
                    }
                }

                // ---- The wake: fading dots where the boat has been.
                [unroll] for (int w = 0; w < 12; w++)
                {
                    float age = _Wake[w].z;
                    if (age >= 1) continue;
                    float dd = distance(world, _Wake[w].xy);
                    float rad = 0.16 + age * 0.45;
                    col = lerp(col, Pale, (1 - smoothstep(rad - mpx, rad + mpx, dd)) * (1 - age) * (1 - age) * 0.55 * _Boat.z);
                }

                // ---- You: rowing, a little hull, bow where it heads, the Apprentice a red dot in it; on foot, the red
                // dot in a pale ring.
                float g = _YouAt.z;
                float2 q = p - (_YouAt.xy - _View.xy) / metres;
                float2 fwd = _Boat.xy;
                float2 right = float2(fwd.y, -fwd.x);
                if (_Boat.w < 0.5)
                {
                    float a = dot(q, fwd) / g, s = dot(q, right) / g;
                    float halfW = 0.36 * sqrt(saturate(1 - a * a)) * (a > 0 ? (1 - a * 0.55) : 1);
                    float hullD = (abs(s) - halfW) * g;
                    float inHull = (1 - smoothstep(-px, px, hullD)) * step(abs(a), 1);
                    float hullEdge = stroke(hullD, px * 0.9, px) * step(abs(a), 1.02);
                    col = lerp(col, Hull, inHull * _Boat.z);
                    col = lerp(col, Ink, hullEdge * _Boat.z);
                    col = lerp(col, Cloak, (1 - smoothstep(g * 0.21 - px, g * 0.21 + px, length(q + fwd * g * 0.16))) * _Boat.z);
                }
                else
                {
                    float d = length(q);
                    col = lerp(col, Hull, (1 - smoothstep(g * 0.42 - px, g * 0.42 + px, d)) * _Boat.z);
                    col = lerp(col, Ink, stroke(d - g * 0.42, px * 0.9, px) * _Boat.z);
                    col = lerp(col, Cloak, (1 - smoothstep(g * 0.27 - px, g * 0.27 + px, d)) * _Boat.z);
                }

                // ---- The frame: darker towards the rim, a dark band, two pale rings, ticks.
                col *= lerp(1, 0.55, smoothstep(0.62, 0.9, r));
                float bandIn = smoothstep(0.885 - px, 0.885 + px, r);
                col = lerp(col, Band, bandIn);
                col = lerp(col, Pale, stroke(r - 0.89, px * 0.8, px) * 0.75);
                col = lerp(col, Pale, stroke(r - 0.975, px * 1.0, px) * 0.85);
                float ang = atan2(p.x, p.y) / 6.2832 * 36;      // 0 at north, one per 10 degrees
                float tick = stroke((frac(ang + 0.5) - 0.5) * 6.2832 / 36 * r, px * 0.7, px);
                bool quarter = abs(frac(ang / 9 + 0.5) - 0.5) * 9 < 0.5;
                float tickLen = quarter ? step(0.9, r) * step(r, 0.968) : step(0.935, r) * step(r, 0.968);
                col = lerp(col, Pale, tick * tickLen * 0.6);

                // A faint grain over all of it, as of paper.
                col *= 0.97 + 0.06 * hash(floor(i.uv * 512));
                return float4(SRGBToLinear(saturate(col)), disc * i.color.a);
            }
            ENDHLSL
        }
    }
}
